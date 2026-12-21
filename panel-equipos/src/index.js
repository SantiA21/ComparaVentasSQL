/**
 * Panel de equipos de CinetCore (Cloudflare Worker + D1).
 *
 *   POST /api/reporte   CinetCore avisa en cada arranque y cuando falla una actualización.
 *                       Header X-Cinet-Clave = REPORTE_CLAVE. No es secreta (viaja dentro del .exe
 *                       público): solo evita que cualquiera llene la base de basura.
 *   GET  /              Panel. Pide usuario (cualquiera) y contraseña = secreto PANEL_CLAVE.
 *   GET  /panel.js      Script del panel.
 *   GET  /api/equipos   Datos del panel en JSON.
 */

const MAX_CUERPO = 8 * 1024;
const MAX_CAMPO = 300;
const MAX_DETALLE = 1000;
const EVENTOS_PANEL = 300;

const SEGURIDAD = {
  "X-Content-Type-Options": "nosniff",
  "Referrer-Policy": "no-referrer",
  "X-Frame-Options": "DENY",
  "Cache-Control": "no-store",
};
const CSP = "default-src 'none'; script-src 'self'; style-src 'unsafe-inline'; connect-src 'self'; " +
  "img-src data:; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    try {
      if (url.pathname === "/api/reporte") {
        if (request.method !== "POST") return texto("Usar POST", 405, { Allow: "POST" });
        return await recibirReporte(request, env);
      }
      if (request.method !== "GET") return texto("Método no permitido", 405, { Allow: "GET" });
      if (!["/", "/panel.js", "/api/equipos"].includes(url.pathname)) return texto("No encontrado", 404);

      const denegado = await exigirClavePanel(request, env);
      if (denegado) return denegado;

      if (url.pathname === "/api/equipos") return json(await leerDatos(env));
      if (url.pathname === "/panel.js")
        return new Response(PANEL_JS, { headers: { "Content-Type": "text/javascript; charset=utf-8", ...SEGURIDAD } });
      return new Response(PANEL_HTML, {
        headers: { "Content-Type": "text/html; charset=utf-8", "Content-Security-Policy": CSP, ...SEGURIDAD },
      });
    } catch (err) {
      console.error(JSON.stringify({ mensaje: "Error no controlado", ruta: url.pathname, error: String((err && err.stack) || err) }));
      return json({ error: "Error interno" }, 500);
    }
  },
};

// ---------------------------------------------------------------- reportes

async function recibirReporte(request, env) {
  if (!env.REPORTE_CLAVE || !(await iguales(request.headers.get("X-Cinet-Clave") || "", env.REPORTE_CLAVE)))
    return texto("Clave incorrecta", 401);

  const largo = Number(request.headers.get("Content-Length"));
  if (!Number.isFinite(largo) || largo <= 0) return texto("Falta Content-Length", 411);
  if (largo > MAX_CUERPO) return texto("Reporte demasiado grande", 413);

  let r;
  try {
    r = JSON.parse(await request.text());
  } catch {
    return texto("JSON inválido", 400);
  }
  if (!r || typeof r !== "object") return texto("JSON inválido", 400);

  const b = {
    equipo: campo(r.equipo),
    carpeta: campo(r.carpeta) || "?",
    usuario: campo(r.usuario),
    version: campo(r.version, 40),
  };
  if (!b.equipo) return texto("Falta el equipo", 400);
  const ahora = new Date().toISOString();

  if (r.tipo === "inicio") await registrarInicio(env, b, ahora, r);
  else if (r.tipo === "fallo") await insertarEvento(env, b, ahora, "fallo", campo(r.detalle, MAX_DETALLE)).run();
  else return texto("Tipo de reporte desconocido", 400);

  return new Response(null, { status: 204 });
}

async function registrarInicio(env, b, ahora, r) {
  const anterior = await env.DB.prepare("SELECT version FROM equipos WHERE equipo = ?1 AND carpeta = ?2")
    .bind(b.equipo, b.carpeta)
    .first();
  // Abrió recién actualizada: por el actualizador nuevo (--updated) o por el Updater.exe viejo (updated.flag).
  const actualizada = r.recienActualizada === true;

  const sentencias = [
    env.DB.prepare(
      `INSERT INTO equipos (equipo, carpeta, usuario, version, windows, origen, updater_viejo, primer_inicio, ultimo_inicio, inicios)
       VALUES (?1, ?2, ?3, ?4, ?5, ?6, ?7, ?8, ?8, 1)
       ON CONFLICT (equipo, carpeta) DO UPDATE SET
         usuario = excluded.usuario,
         version = excluded.version,
         windows = excluded.windows,
         updater_viejo = COALESCE(excluded.updater_viejo, equipos.updater_viejo),
         ultimo_inicio = excluded.ultimo_inicio,
         inicios = equipos.inicios + 1`,
    ).bind(b.equipo, b.carpeta, b.usuario, b.version, campo(r.windows), actualizada ? "actualizacion" : "normal",
      campo(r.updaterViejo), ahora),
  ];

  if (!anterior) {
    sentencias.push(insertarEvento(env, b, ahora, "nuevo",
      actualizada ? `Primer reporte, recién actualizada a la ${b.version}` : `Primer reporte, con la ${b.version}`));
  } else if (anterior.version !== b.version) {
    sentencias.push(actualizada
      ? insertarEvento(env, b, ahora, "actualizada", `${anterior.version} → ${b.version}`)
      : insertarEvento(env, b, ahora, "cambio", `${anterior.version} → ${b.version}, sin pasar por el actualizador`));
  }
  await env.DB.batch(sentencias);
}

function insertarEvento(env, b, fecha, tipo, detalle) {
  return env.DB.prepare(
    "INSERT INTO eventos (fecha, equipo, carpeta, usuario, version, tipo, detalle) VALUES (?1, ?2, ?3, ?4, ?5, ?6, ?7)",
  ).bind(fecha, b.equipo, b.carpeta, b.usuario, b.version, tipo, detalle);
}

// ---------------------------------------------------------------- panel

async function leerDatos(env) {
  const [equipos, eventos] = await env.DB.batch([
    env.DB.prepare("SELECT * FROM equipos ORDER BY ultimo_inicio DESC"),
    env.DB.prepare(`SELECT * FROM eventos ORDER BY id DESC LIMIT ${EVENTOS_PANEL}`),
  ]);
  return {
    equipos: equipos.results,
    eventos: eventos.results,
    ultimaPublicada: await ultimaVersionPublicada(env),
    generado: new Date().toISOString(),
  };
}

/** Versión del último release (no pre-release) en GitHub, o null si todavía no hay ninguno. */
async function ultimaVersionPublicada(env) {
  if (!env.REPO_RELEASES) return null;
  try {
    const res = await fetch(`https://api.github.com/repos/${env.REPO_RELEASES}/releases/latest`, {
      headers: { "User-Agent": "cinetcore-equipos", Accept: "application/vnd.github+json" },
      cf: { cacheTtl: 300, cacheEverything: true },
    });
    if (!res.ok) {
      await res.body?.cancel();
      return null; // 404 mientras no haya releases
    }
    const release = await res.json();
    return String(release.tag_name || "").replace(/^v/, "") || null;
  } catch (err) {
    console.warn(JSON.stringify({ mensaje: "No se pudo leer la última versión de GitHub", error: String(err) }));
    return null;
  }
}

async function exigirClavePanel(request, env) {
  if (!env.PANEL_CLAVE) return texto("Falta configurar el secreto PANEL_CLAVE del Worker.", 503);
  let clave = "";
  const auth = request.headers.get("Authorization") || "";
  if (auth.startsWith("Basic ")) {
    try {
      const plano = new TextDecoder().decode(Uint8Array.from(atob(auth.slice(6)), (c) => c.charCodeAt(0)));
      clave = plano.slice(plano.indexOf(":") + 1);
    } catch {
      clave = "";
    }
  }
  if (clave && (await iguales(clave, env.PANEL_CLAVE))) return null;
  return texto("Se necesita la contraseña del panel.", 401, {
    "WWW-Authenticate": 'Basic realm="Panel CinetCore", charset="UTF-8"',
  });
}

// ---------------------------------------------------------------- utilidades

/** Compara sin que el tiempo revele cuánto coinciden: se comparan los SHA-256, que tienen siempre el mismo largo. */
async function iguales(a, b) {
  const enc = new TextEncoder();
  const [ha, hb] = await Promise.all([a, b].map((v) => crypto.subtle.digest("SHA-256", enc.encode(v))));
  if (crypto.subtle.timingSafeEqual) return crypto.subtle.timingSafeEqual(ha, hb);
  const x = new Uint8Array(ha), y = new Uint8Array(hb);
  let diferencia = 0;
  for (let i = 0; i < x.length; i++) diferencia |= x[i] ^ y[i];
  return diferencia === 0;
}

function campo(valor, max = MAX_CAMPO) {
  if (valor === undefined || valor === null) return null;
  const s = String(valor).replace(/[\u0000-\u001f\u007f]/g, " ").trim();
  return s ? s.slice(0, max) : null;
}

function texto(cuerpo, status = 200, headers = {}) {
  return new Response(cuerpo, { status, headers: { "Content-Type": "text/plain; charset=utf-8", ...SEGURIDAD, ...headers } });
}

function json(datos, status = 200) {
  return new Response(JSON.stringify(datos), { status, headers: { "Content-Type": "application/json; charset=utf-8", ...SEGURIDAD } });
}

// ---------------------------------------------------------------- página

const PANEL_HTML = `<!doctype html>
<html lang="es">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>CinetCore · Equipos y versiones</title>
<style>
:root {
  color-scheme: light dark;
  --fondo: #f5f6f8; --panel: #ffffff; --texto: #1b1f24; --suave: #5f6874; --borde: #e1e4e9;
  --ok: #17784a; --ok-fondo: #e2f3e9; --aviso: #8f5300; --aviso-fondo: #fcefd8;
  --error: #b42318; --error-fondo: #fde6e3; --acento: #0a7fbf;
}
@media (prefers-color-scheme: dark) {
  :root {
    --fondo: #111418; --panel: #181c22; --texto: #e6e9ed; --suave: #98a2b0; --borde: #2a3039;
    --ok: #62d097; --ok-fondo: #15321f; --aviso: #efb655; --aviso-fondo: #372a12;
    --error: #ff8b7c; --error-fondo: #3b1916; --acento: #50b4ea;
  }
}
* { box-sizing: border-box; }
body { margin: 0; font: 14px/1.45 "Segoe UI", system-ui, -apple-system, sans-serif; background: var(--fondo); color: var(--texto); }
header { padding: 22px 28px 6px; }
h1 { font-size: 20px; margin: 0 0 4px; font-weight: 600; }
.sub { color: var(--suave); }
main { padding: 12px 28px 40px; display: grid; gap: 18px; }
.tarjetas { display: grid; grid-template-columns: repeat(auto-fit, minmax(160px, 1fr)); gap: 12px; }
.tarjeta { background: var(--panel); border: 1px solid var(--borde); border-radius: 10px; padding: 14px 16px; }
.tarjeta .num { font-size: 26px; font-weight: 600; font-variant-numeric: tabular-nums; }
.tarjeta .lbl { color: var(--suave); font-size: 12.5px; }
.tarjeta.alerta .num { color: var(--error); }
.tarjeta.pendiente .num { color: var(--aviso); }
section { background: var(--panel); border: 1px solid var(--borde); border-radius: 10px; overflow: hidden; }
section h2 { font-size: 15px; font-weight: 600; margin: 0; padding: 12px 16px; border-bottom: 1px solid var(--borde);
  display: flex; gap: 12px; align-items: center; flex-wrap: wrap; }
.controles { margin-left: auto; display: flex; gap: 14px; align-items: center; font-weight: 400; font-size: 13px; }
input[type=search] { padding: 6px 10px; border: 1px solid var(--borde); border-radius: 6px; background: var(--fondo);
  color: var(--texto); min-width: 240px; font: inherit; }
.versiones { display: flex; gap: 8px; flex-wrap: wrap; padding: 12px 16px; }
.tabla { overflow-x: auto; }
table { border-collapse: collapse; width: 100%; }
th, td { text-align: left; padding: 8px 12px; border-bottom: 1px solid var(--borde); white-space: nowrap; vertical-align: top; }
th { font-size: 11.5px; text-transform: uppercase; letter-spacing: .04em; color: var(--suave); font-weight: 600; }
tbody tr:last-child td { border-bottom: none; }
td.largo { white-space: normal; min-width: 260px; max-width: 520px; }
td.num { text-align: right; font-variant-numeric: tabular-nums; }
.chip { display: inline-block; padding: 1px 8px; border-radius: 999px; font-size: 12px; font-weight: 600; }
.ok { background: var(--ok-fondo); color: var(--ok); }
.aviso { background: var(--aviso-fondo); color: var(--aviso); }
.error { background: var(--error-fondo); color: var(--error); }
.neutro { color: var(--suave); border: 1px solid var(--borde); }
.suave { color: var(--suave); }
.chica { font-size: 12px; }
tr.inactivo td { opacity: .55; }
.vacio { padding: 22px 16px; color: var(--suave); }
</style>
</head>
<body>
<header>
  <h1>CinetCore · Equipos y versiones</h1>
  <div class="sub" id="sub">Cargando…</div>
</header>
<main>
  <div class="tarjetas" id="tarjetas"></div>
  <section>
    <h2>Versiones en uso <span class="suave chica">(equipos abiertos en los últimos 30 días)</span></h2>
    <div class="versiones" id="versiones"></div>
  </section>
  <section>
    <h2>Equipos
      <span class="controles">
        <label><input type="checkbox" id="soloDesactualizados"> Solo desactualizados</label>
        <input type="search" id="buscar" placeholder="Buscar equipo, usuario o carpeta" aria-label="Buscar">
      </span>
    </h2>
    <div class="tabla"><table>
      <thead><tr><th>Equipo</th><th>Usuario</th><th>Versión</th><th>Último inicio</th><th>Último evento</th><th>Llegó</th>
        <th>Updater viejo</th><th>Inicios</th><th>Carpeta</th></tr></thead>
      <tbody id="equipos"></tbody>
    </table></div>
  </section>
  <section>
    <h2>Últimos eventos</h2>
    <div class="tabla"><table>
      <thead><tr><th>Fecha</th><th>Equipo</th><th>Usuario</th><th>Versión</th><th>Evento</th><th>Detalle</th></tr></thead>
      <tbody id="eventos"></tbody>
    </table></div>
  </section>
</main>
<script src="/panel.js"></script>
</body>
</html>`;

// Todo lo que viene de los equipos se agrega como texto (textContent), nunca como HTML:
// la clave de reporte es pública y cualquiera podría mandar datos armados.
const PANEL_JS = String.raw`(function () {
  "use strict";
  var DIAS_INACTIVO = 30;
  var $ = function (id) { return document.getElementById(id); };

  function el(tag, clase, hijos, titulo) {
    var n = document.createElement(tag);
    if (clase) n.className = clase;
    if (titulo) n.title = titulo;
    [].concat(hijos === undefined ? [] : hijos).forEach(function (h) {
      n.append(h instanceof Node ? h : document.createTextNode(h === null || h === undefined ? "" : String(h)));
    });
    return n;
  }
  function chip(texto, clase, titulo) { return el("span", "chip " + clase, texto, titulo); }
  function compararVersion(a, b) {
    var pa = String(a || "0").split(".").map(Number), pb = String(b || "0").split(".").map(Number);
    for (var i = 0; i < 4; i++) { var d = (pa[i] || 0) - (pb[i] || 0); if (d) return d; }
    return 0;
  }
  function fecha(iso) { return iso ? new Date(iso).toLocaleString("es-AR", { dateStyle: "short", timeStyle: "short" }) : ""; }
  function hace(iso) {
    var min = (Date.now() - new Date(iso).getTime()) / 60000;
    if (min < 1) return "recién";
    if (min < 60) return "hace " + Math.round(min) + " min";
    var h = min / 60; if (h < 24) return "hace " + Math.round(h) + " h";
    var d = Math.round(h / 24); return "hace " + d + (d === 1 ? " día" : " días");
  }
  function diasDesde(iso) { return (Date.now() - new Date(iso).getTime()) / 86400000; }
  var CLASE_EVENTO = { fallo: "error", actualizada: "ok", cambio: "aviso", nuevo: "neutro" };
  var NOMBRE_EVENTO = { fallo: "Falló la actualización", actualizada: "Se actualizó", cambio: "Cambió de versión", nuevo: "Primer reporte" };

  function tarjeta(numero, etiqueta, clase) {
    return el("div", "tarjeta" + (clase ? " " + clase : ""), [el("div", "num", numero), el("div", "lbl", etiqueta)]);
  }

  fetch("/api/equipos", { cache: "no-store" })
    .then(function (r) { if (!r.ok) throw new Error("HTTP " + r.status); return r.json(); })
    .then(mostrar)
    .catch(function (e) { $("sub").textContent = "No se pudieron cargar los datos: " + e.message; });

  function mostrar(datos) {
    var equipos = datos.equipos, eventos = datos.eventos;
    var vistas = equipos.map(function (e) { return e.version; }).filter(Boolean).sort(compararVersion);
    var ultima = datos.ultimaPublicada || vistas[vistas.length - 1] || null;
    var activos = equipos.filter(function (e) { return diasDesde(e.ultimo_inicio) <= DIAS_INACTIVO; });
    var desactualizado = function (e) { return ultima && compararVersion(e.version, ultima) < 0; };
    var fallosSemana = eventos.filter(function (ev) { return ev.tipo === "fallo" && diasDesde(ev.fecha) <= 7; });

    $("sub").textContent = (datos.ultimaPublicada
      ? "Última versión publicada: " + datos.ultimaPublicada
      : "Todavía no hay versiones publicadas en GitHub" + (ultima ? " (la más nueva reportada es la " + ultima + ")" : ""))
      + " · datos de " + fecha(datos.generado);

    $("tarjetas").replaceChildren(
      tarjeta(equipos.length, "equipos reportaron alguna vez"),
      tarjeta(activos.length, "abiertos en los últimos " + DIAS_INACTIVO + " días"),
      tarjeta(activos.filter(function (e) { return !desactualizado(e); }).length, "activos al día" + (ultima ? " (" + ultima + " o más nueva)" : "")),
      tarjeta(activos.filter(desactualizado).length, "activos desactualizados", activos.some(desactualizado) ? "pendiente" : ""),
      tarjeta(fallosSemana.length, "actualizaciones fallidas en 7 días", fallosSemana.length ? "alerta" : ""));

    var porVersion = {};
    activos.forEach(function (e) { var v = e.version || "?"; porVersion[v] = (porVersion[v] || 0) + 1; });
    var versiones = Object.keys(porVersion).sort(compararVersion).reverse();
    $("versiones").replaceChildren.apply($("versiones"), versiones.length
      ? versiones.map(function (v) {
          var clase = !ultima || compararVersion(v, ultima) >= 0 ? "ok" : "aviso";
          return chip(v + " · " + porVersion[v] + (porVersion[v] === 1 ? " equipo" : " equipos"), clase);
        })
      : [el("span", "suave", "Ningún equipo abrió CinetCore en los últimos " + DIAS_INACTIVO + " días.")]);

    var ultimoEvento = {};
    eventos.forEach(function (ev) { var k = ev.equipo + "|" + ev.carpeta; if (!ultimoEvento[k]) ultimoEvento[k] = ev; });

    function dibujarEquipos() {
      var texto = $("buscar").value.trim().toLowerCase();
      var solo = $("soloDesactualizados").checked;
      var filas = equipos.filter(function (e) {
        if (solo && !desactualizado(e)) return false;
        return !texto || [e.equipo, e.usuario, e.carpeta].some(function (v) { return String(v || "").toLowerCase().indexOf(texto) >= 0; });
      }).map(function (e) {
        var ev = ultimoEvento[e.equipo + "|" + e.carpeta];
        var llego = e.origen === "actualizacion"
          ? chip("Sola", "ok", "El primer reporte llegó al abrirse recién actualizada.")
          : chip("A mano", "neutro", "El primer reporte llegó sin venir de una actualización: se copió el .exe o ya estaba instalada.");
        var tr = el("tr", diasDesde(e.ultimo_inicio) > DIAS_INACTIVO ? "inactivo" : "", [
          el("td", "", el("strong", "", e.equipo)),
          el("td", "", e.usuario),
          el("td", "", chip(e.version || "?", desactualizado(e) ? "aviso" : "ok")),
          el("td", "", [hace(e.ultimo_inicio), el("div", "suave chica", fecha(e.ultimo_inicio))]),
          el("td", "largo", ev ? [chip(NOMBRE_EVENTO[ev.tipo] || ev.tipo, CLASE_EVENTO[ev.tipo] || "neutro"), " ",
            el("span", "", ev.detalle), el("div", "suave chica", fecha(ev.fecha))] : el("span", "suave", "—")),
          el("td", "", llego),
          el("td", "suave chica", e.updater_viejo || "—"),
          el("td", "num", e.inicios),
          el("td", "suave chica", e.carpeta),
        ]);
        return tr;
      });
      $("equipos").replaceChildren.apply($("equipos"), filas.length ? filas
        : [el("tr", "", el("td", "vacio", equipos.length ? "Ningún equipo coincide con el filtro." : "Todavía no reportó ningún equipo."))]);
      if (!filas.length) $("equipos").firstChild.firstChild.colSpan = 9;
    }
    $("buscar").addEventListener("input", dibujarEquipos);
    $("soloDesactualizados").addEventListener("change", dibujarEquipos);
    dibujarEquipos();

    var filasEventos = eventos.slice(0, 100).map(function (ev) {
      return el("tr", "", [
        el("td", "", [fecha(ev.fecha), el("div", "suave chica", hace(ev.fecha))]),
        el("td", "", el("strong", "", ev.equipo)),
        el("td", "", ev.usuario),
        el("td", "", ev.version),
        el("td", "", chip(NOMBRE_EVENTO[ev.tipo] || ev.tipo, CLASE_EVENTO[ev.tipo] || "neutro")),
        el("td", "largo", ev.detalle),
      ]);
    });
    $("eventos").replaceChildren.apply($("eventos"), filasEventos.length ? filasEventos
      : [el("tr", "", el("td", "vacio", "Todavía no hay eventos."))]);
    if (!filasEventos.length) $("eventos").firstChild.firstChild.colSpan = 6;
  }
})();
`;
