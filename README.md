# CinetCore

**Plataforma Integral de Gestión, Auditoría, Diagnóstico y Rescate de Ventas para Cinet / Mostaza ERP / GMG ERP**

---

## 📌 Descripción General

**CinetCore** es una aplicación de escritorio corporativa desarrollada en **.NET 8 (Windows Forms)** con arquitectura moderna y optimizada para operar sobre infraestructuras comerciales de franquicias y locales propios. Proporciona a los equipos técnicos, auditores, supervisores y operadores herramientas avanzadas para la comparación de auditorías fiscales, consulta de comprobantes en bases locales y remotas (Linked Servers), rescate de transacciones críticas (**SalvaVentas**), sincronización de precios vía API y administración de usuarios en **MOSTAZA_ERP** y **GMG_ERP**.

---

## 🚀 Arquitectura y Stack Tecnológico

- **Framework Core**: `.NET 8.0-windows` (C# 12, WinForms con diseño UI moderno y modo autocomtenido).
- **Distribución Single-File**: Configurado para publicarse como un único ejecutable auto-contenido (`PublishSingleFile=true`, `SelfContained=true`, x64), sin requerir la pre-instalación manual de los runtimes de .NET en las estaciones de usuario.
- **Acceso a Datos**: 
  - **Dapper + ADO.NET (`System.Data.SqlClient`)**: Consultas SQL optimizadas en rendimiento para bases de datos SQL Server locales y servidores remotos.
  - **Linked Servers Automáticos**: Gestión dinámica de servidores vinculados para consultar puntos de venta (PDV/Cajas) de forma directa desde nodos centrales o Backoffice.
- **Integración API REST**: Client HTTP (`System.Net.Http`, `System.Text.Json`) con soporte para consultas paginadas hacia microservicios y APIs de listas de precios.
- **Procesamiento de Archivos Excel**: **ClosedXML** para lectura de planillas de ventas masivas y exportación estructurada con filtros aplicados.
- **Configuración de Entorno**: Sistema híbrido basado en `dbconfig.ini` (ignorado en control de versiones para proteger credenciales) y recursos embebidos.

---

## 📂 Estructura del Proyecto

```text
CinetCore/
├── DTOs/                  # Objetos de transferencia de datos (Precios, Ventas, Usuarios, etc.)
├── Data/                  # Capa de Acceso a Datos (DataAccess.cs, gestión de conexiones, parsing de INI)
├── Forms/                 # Módulos y pantallas de la interfaz de usuario
│   ├── Inicio/            # Menú principal y barra de estado de la versión
│   ├── Ventas/            # Consultas de ventas puntuales y ventas CAEA (Linked Servers)
│   ├── Salvaventas/       # Módulo avanzado de diagnóstico y rescate/reparación de ventas
│   ├── Precios/           # Visualización paginada y filtrado de listas de precios API
│   ├── Sucursales/        # Consulta de sucursales/locales y alta de sucursal FE
│   ├── Usuarios/          # Gestión y consulta de usuarios MOSTAZA_ERP, GMG_ERP y Backoffice
│   ├── Comunes/           # Formulario de clave de seguridad autorizada (FrmClave)
│   └── ChangeLog/         # Visualización de novedades y notas de versión
├── Infrastructure/        # Servicios de infraestructura y clientes externos
├── Models/                # Entidades de dominio
├── Services/              # Lógica de negocio encapsulada (SalvaVentas, LinkedServers, API Precios)
├── Utils/                 # Utilidades comunes (Alertas, UIHelper, Logger, AppInfo)
├── Cinet.Actualizador/    # Librería de actualización automática (independiente de CinetCore)
├── panel-equipos/         # Worker de Cloudflare: panel de equipos y versiones
├── repo/changelog.txt     # Novedades de cada versión (se embeben en el .exe)
├── dbconfig.example.ini   # Plantilla de configuración de conexiones y contraseñas SQL
├── publicar.ps1           # Compila y publica una versión como release de GitHub
├── README.md              # Documentación técnica general del repositorio
└── manual_usuario.txt     # Manual de usuario final (distribuible con el ejecutable)
```

---

## 🛠️ Módulos y Funcionalidades del Sistema

### 1. Auditoría y Comparación de Ventas desde Excel (`FormComparaExcel`)
- Permite importar un archivo Excel conteniendo auditorías de ventas y validar transacción por transacción contra las bases de datos `MOSTAZA_ERP` o `GMG_ERP`.
- Descompone inteligentemente el campo `ID Unico` en sus elementos estructurales: **Sucursal**, **Número de Comprobante** y **Tipo de Comprobante**.
- Verifica coincidencias contables e informa diferencias de importe, CAE, fecha o inexistencia del registro.
- Soporta filtrado en grilla y **exportación a Excel** con ClosedXML conservando los filtros activos.

### 2. Consulta de Venta Puntual (`FormConsultaVenta`)
- Búsqueda en tiempo real por parámetros unívocos (`Sucursal`, `Número`, `Tipo`).
- Devuelve el detalle completo del comprobante: caja emisora, CAE, fecha/hora, local e importe total, indicando explícitamente el estado del registro en SQL Server.

### 3. Ventas con CAEA por Linked Server (`FormLinkedServer`)
- Conecta nodos Backoffice con cajas remotas (PDV) para supervisar comprobantes emitidos con CAEA.
- Verifica y crea automáticamente objetos **Linked Server** en el motor SQL en tiempo de ejecución utilizando la credencial configurada en `dbconfig.ini`.
- Lista cajas, sucursales y nombres de host (equipos) vinculados.

### 4. Modificación Autorizada de Importes (`FormModifImporte`)
- Permite el ajuste contable de comprobantes en tablas core (`VENTAS_T`, `VAL_MOVIMIENTOS`).
- Requiere autenticación mediante **clave de seguridad** (`FrmClave`) y audita los intentos en el sistema de logs.
- Recalcula automáticamente valores tributarios base (`SUBTOTAL`, `TOTAL`, `IVA1`, `NETO1`).

### 5. SalvaVentas (`FormMainSalvaventas` / `FormConexionSalvaventas`)
- Módulo especializado de **diagnóstico, rescate y re-inserción de transacciones**.
- Permite buscar ventas en equipos específicos o por Hostname, inspeccionando si el encabezado existe sin movimientos o viceversa.
- Ofrece capacidades para **insertar registros `VAL_MOVIMIENTOS`** faltantes (EFECTIVO, MERPAGO, HNC) o reinsertar comprobantes completos desde la base del PDV a la base central del local.

### 6. Gestión de Usuarios y Conexión Remota (`FormUsuariosMostazaERP`, `FormUsuariosGmgERP`, `FormConexionRemota`)
- Listados y administración de operadores en `MOSTAZA_ERP`, `GMG_ERP` o servidores **Backoffice remotos**.
- Búsqueda multi-criterio (DNI, Nombre, Apellido, Usuario Cinet) y filtrado por **Categoría** y **Estado**.

### 7. Consulta de Precios vía API REST (`FormPreciosMostaza_ERP`, `FormPreciosGmg_ERP`)
- Conexión al microservicio REST para consulta de listas de precios y artículos.
- Paginación dinámica en cliente y servidor con control optimizado de peticiones (debounce/timer).

### 8. Configuración de Sucursales FE (`FormInsertarSucursalFE` & `FormVerSucursales`)
- Visor integral de sucursales, cajas y locales activos.
- Módulo para alta y asociación de configuración de Facturación Electrónica (FE).

---

## ⚙️ Configuración del Entorno (`dbconfig.ini`)

Para ejecutar la aplicación en un entorno local o de producción, se debe copiar la plantilla `dbconfig.example.ini` como `dbconfig.ini` en el directorio de ejecución de la aplicación:

```ini
; Contraseña utilizada para crear servidores vinculados (Linked Servers)
LinkedServerPassword=PASSWORD_SQL_LINKED_SERVER

[MOSTAZA_ERP]
ConnectionString=Server=172.16.0.34;Database=MOSTAZA_ERP;User Id=sa;Password=PASSWORD_AQUI;

[GMG_ERP]
ConnectionString=Server=172.16.0.34;Database=GMG_ERP;User Id=sa;Password=PASSWORD_AQUI;
```

> [!IMPORTANT]
> El archivo `dbconfig.ini` está excluido en el `.gitignore` por contener credenciales sensibles. Nunca comitear contraseñas reales al repositorio.

---

## 📦 Compilación y Publicación

Se distribuye como un único `CinetCore.exe` autocontenido (x64): las PCs no necesitan tener .NET instalado.
Las versiones se publican como releases de GitHub en [`SantiA21/cinetcore-releases`](https://github.com/SantiA21/cinetcore-releases), de donde las bajan las PCs.

### Publicar una versión (`publicar.ps1`)

Requisito: [GitHub CLI](https://cli.github.com/) con una cuenta que pueda escribir en ese repositorio
(`winget install GitHub.cli` y después `gh auth login`).

1. Agregar las novedades al principio de `repo\changelog.txt` con el número de versión nuevo, por ejemplo `[1.28.0]`. Son las que ve el usuario al actualizar.
2. Ejecutar uno de estos:
   ```powershell
   .\publicar.ps1 1.28.0 -SoloCompilar   # solo genera los archivos en bin\publicar\1.28.0, no sube nada
   .\publicar.ps1 1.28.0 -Prueba         # lo sube como pre-release: ninguna PC se actualiza sola
   .\publicar.ps1 1.28.0                 # lo publica para todas las PCs
   ```
   Con `-Obligatoria` la ventana de actualización no ofrece "Más tarde".
3. Commitear el cambio de versión de `Properties\AssemblyInfo.cs` y el changelog.

El script exige que la primera entrada del changelog sea la de esa versión, pone el número en `AssemblyInfo.cs`, compila, verifica que el `.exe` no contenga contraseñas de `dbconfig.ini` (el repositorio de releases es público), genera `version.json` con el SHA-256 del `.exe` y pide escribir `SI` antes de subir.

Cuando una versión pasa a ser la última (al publicarla sin `-Prueba` o con `gh release edit … --latest`), GitHub puede seguir entregando el `version.json` de la anterior durante uno o dos minutos, hasta que se actualiza su caché. No hace falta hacer nada: una PC que abra CinetCore en ese rato no ve la actualización y la recibe la próxima vez. Para ver qué versión están recibiendo las PCs:
```powershell
(Invoke-RestMethod https://github.com/SantiA21/cinetcore-releases/releases/latest/download/version.json).version
```

### Probar una versión en una sola PC

1. Publicarla con `-Prueba`.
2. En el `dbconfig.ini` de esa PC agregar:
   ```ini
   UrlActualizaciones=https://github.com/SantiA21/cinetcore-releases/releases/download/v1.28.0/version.json
   ```
3. Si anda bien, pasarla a todas las PCs:
   ```powershell
   gh release edit v1.28.0 --repo SantiA21/cinetcore-releases --prerelease=false --latest
   ```
4. Sacar esa línea del `dbconfig.ini`: mientras esté, esa PC solo mira esa versión y no recibe las siguientes.

---

## 🔄 Actualización Automática (`Cinet.Actualizador`)

La lógica está en la librería `Cinet.Actualizador`, que no depende de CinetCore; `Services/Update/UpdateChecker.cs` la configura.

1. Al iniciar, CinetCore lee `version.json` del último release (los pre-release se ignoran). Sin internet, o si no hay respuesta en 5 s, sigue normalmente y lo deja en el log.
2. Si hay una versión más nueva, muestra sus novedades con **Actualizar ahora** y **Más tarde**.
3. Baja el `.exe` como `CinetCore_new.exe` y verifica el SHA-256 de `version.json`. Si no coincide, o la descarga se corta o se cancela, borra lo bajado y no cambia nada.
4. Renombra el `.exe` en uso a `CinetCore_old.exe` (Windows permite renombrar un `.exe` abierto, pero no sobrescribirlo), pone el nuevo en su lugar y lo abre con `--updated`. Abrirlo puede tardar varios segundos porque Windows y el antivirus lo revisan; mientras tanto la ventana avisa que está trabajando.
5. Si la versión nueva se cierra con error antes de mostrar su ventana, vuelve a poner la anterior y avisa.
6. La versión nueva muestra sus novedades (van dentro del `.exe`: se toman de `repo\changelog.txt` al compilar) y borra `CinetCore_old.exe`.

No se actualiza si hay otra ventana de CinetCore abierta desde la misma carpeta. Ejecutando desde Visual Studio no busca actualizaciones.

Hasta la 1.26.0 se usaba otro sistema: `Updater.exe` con `version.txt` y `repo/CinetCore.exe` de este repositorio. Las versiones nuevas borran el `Updater.exe` viejo al iniciar.

### Panel de equipos

Cada arranque avisa a un panel (Worker de Cloudflare) qué equipo, usuario de Windows y versión abrió CinetCore, y también si falló una actualización. Sirve para ver qué PCs quedaron desactualizadas. Cómo publicarlo: [`panel-equipos/README.md`](panel-equipos/README.md). En una PC se puede apagar con `UrlReporteEquipos=no` en `dbconfig.ini`.

---

## 📋 Sistema de Logging y Diagnóstico

CinetCore integra un motor de registro local que escribe reportes organizados por fecha en la carpeta `Logs` del directorio del ejecutable:

- **`error_YYYY-MM-DD.txt`**: Captura de excepciones no controladas, fallos de conexión SQL o errores de validación.
- **`query_YYYY-MM-DD.txt`**: Registro de auditoría de las consultas y procedimientos ejecutados en base de datos.
- **`info_YYYY-MM-DD.txt`**: Trazas informativas del ciclo de vida de la aplicación, inicios de sesión y actualizaciones.

---

## 🤝 Soporte y Contribución

- Para reportes de errores de usuarios finales, remitir el archivo de la carpeta `Logs/` correspondiente a la fecha del incidente junto al número de versión mostrado en el pie de página de la aplicación.
- Para cambios en el repositorio, mantener la coherencia de estilos de UI mediante `CinetCore.Utils.UIHelper.ApplyModernTheme(this)` y el patrón de acceso a datos centralizado en `DataAccess.cs`.
