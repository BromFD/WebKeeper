CREATE TABLE IF NOT EXISTS raw_data (
    hash     bytea PRIMARY KEY,                 -- SHA-256 от ИСХОДНЫХ байтов
    data     bytea NOT NULL,
    encoding text NOT NULL DEFAULT 'raw' 
    CHECK (encoding IN ('raw', 'br', 'avif'))
);

CREATE TABLE IF NOT EXISTS domain (
    domain   text PRIMARY KEY,
    main_url text NOT NULL
);

CREATE TABLE IF NOT EXISTS snapshots (
    id         uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    domain     text NOT NULL REFERENCES domain ON DELETE CASCADE,
    started_at timestamptz NOT NULL DEFAULT now(),
    status     text NOT NULL DEFAULT 'running'   -- running / done / failed
);

CREATE TABLE IF NOT EXISTS meta (
    id            uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    snapshot_id   uuid NOT NULL REFERENCES snapshots ON DELETE CASCADE,
    seq           int  NOT NULL,                 -- порядок получения ответа
    url           text NOT NULL,
    method        text NOT NULL DEFAULT 'GET',
    status        int  NOT NULL,
    resource_type text NOT NULL,                 -- document, script, image...
    content_type  text NOT NULL DEFAULT 'application/octet-stream',
    headers       jsonb NOT NULL DEFAULT '{}',
    hash          bytea REFERENCES raw_data      -- NULL у редиректов и пустых ответов
);

CREATE INDEX IF NOT EXISTS  meta_lookup_idx ON meta (snapshot_id, md5(url));