-- Base D1 del panel de equipos. Se puede volver a ejecutar: no borra datos.

-- Una fila por equipo y carpeta donde se abre CinetCore.
CREATE TABLE IF NOT EXISTS equipos (
    equipo        TEXT NOT NULL,
    carpeta       TEXT NOT NULL,
    usuario       TEXT,
    version       TEXT,
    windows       TEXT,
    -- Cómo llegó el primer reporte: 'actualizacion' (abrió recién actualizada) o 'normal'.
    origen        TEXT,
    -- Tamaño y fecha del Updater.exe viejo si estaba en la carpeta (se borra al iniciar).
    updater_viejo TEXT,
    primer_inicio TEXT NOT NULL,
    ultimo_inicio TEXT NOT NULL,
    inicios       INTEGER NOT NULL DEFAULT 0,
    PRIMARY KEY (equipo, carpeta)
);

-- Historial: primer reporte, cambios de versión y actualizaciones fallidas.
CREATE TABLE IF NOT EXISTS eventos (
    id      INTEGER PRIMARY KEY AUTOINCREMENT,
    fecha   TEXT NOT NULL,
    equipo  TEXT NOT NULL,
    carpeta TEXT NOT NULL,
    usuario TEXT,
    version TEXT,
    tipo    TEXT NOT NULL,   -- nuevo | actualizada | cambio | fallo
    detalle TEXT
);

CREATE INDEX IF NOT EXISTS eventos_equipo ON eventos (equipo, carpeta, id);
