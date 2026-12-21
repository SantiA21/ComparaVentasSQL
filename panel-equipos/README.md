# Panel de equipos de CinetCore

Publicado en **https://cinetcore-equipos.nahuelcavs21.workers.dev** (base D1 `cinetcore-equipos`, región ENAM).

Worker de Cloudflare con una base D1. Cada vez que se abre CinetCore, la app le avisa equipo, usuario de Windows,
versión y carpeta (`Services/Update/ReporteEquipo.cs`), y también cuando falla una actualización. El panel muestra
qué versión tiene cada PC, cuáles están desactualizadas y los últimos eventos.

- `POST /api/reporte`: lo usa CinetCore. Exige el header `X-Cinet-Clave` = `REPORTE_CLAVE`. Esa clave **no es secreta**
  (viaja dentro del `.exe`, que es público): solo filtra basura.
- `GET /`: el panel. Pide una contraseña (el usuario puede ser cualquiera), que es el secreto `PANEL_CLAVE`.
  Mientras no esté cargada, el panel responde 503.

## Publicarlo (una sola vez)

Desde esta carpeta, con una cuenta de Cloudflare en la que se pueda crear Workers. `npm install` instala wrangler.

La primera vez, crear un perfil de wrangler atado a esta carpeta: así los comandos de acá usan la cuenta de la
empresa y no la que se use para otros trabajos en la misma PC. `--browser=false` muestra el enlace en vez de abrirlo:
abrirlo en una ventana privada y entrar con la cuenta correcta.
```powershell
npx wrangler auth create cinet --browser=false
npx wrangler auth activate cinet
```

1. Crear la base y copiar el `database_id` que devuelve en `wrangler.jsonc`:
   ```powershell
   npx wrangler d1 create cinetcore-equipos
   ```
2. Crear las tablas:
   ```powershell
   npx wrangler d1 execute cinetcore-equipos --remote --file schema.sql
   ```
3. Publicar el Worker:
   ```powershell
   npx wrangler deploy
   ```
4. Cargar la contraseña del panel (la pide por teclado):
   ```powershell
   npx wrangler secret put PANEL_CLAVE
   ```
5. Poner la dirección que mostró `deploy` + `/api/reporte` en `UrlPorDefecto` de `Services/Update/ReporteEquipo.cs`,
   por ejemplo `https://cinetcore-equipos.<subdominio>.workers.dev/api/reporte`, y compilar la versión nueva.
   Hasta que esté puesta, CinetCore no reporta nada (salvo que `dbconfig.ini` tenga `UrlReporteEquipos`).

Para cambiar el panel después: editar `src/index.js` y repetir `npx wrangler deploy`. `schema.sql` se puede volver a
ejecutar sin perder datos.

## En cada PC

`UrlReporteEquipos` en `dbconfig.ini` cambia la dirección, o apaga el reporte con `UrlReporteEquipos=no`.
Ejecutando desde Visual Studio nunca se reporta.
