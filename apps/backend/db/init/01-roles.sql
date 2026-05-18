-- Soma database roles
-- soma_admin is created by the postgres image from POSTGRES_USER and owns the DB.
-- soma_app   — application connections, subject to RLS (Phase 2 enables RLS).
-- soma_platform — platform-admin connections, will bypass RLS.

CREATE ROLE soma_app   WITH LOGIN PASSWORD 'soma_app_pw'   NOINHERIT;
CREATE ROLE soma_platform WITH LOGIN PASSWORD 'soma_platform_pw' NOINHERIT BYPASSRLS;

GRANT CONNECT ON DATABASE soma TO soma_app, soma_platform;

-- Default privileges so future tables created by soma_admin are usable by app roles.
ALTER DEFAULT PRIVILEGES IN SCHEMA public
    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO soma_app, soma_platform;
ALTER DEFAULT PRIVILEGES IN SCHEMA public
    GRANT USAGE, SELECT ON SEQUENCES TO soma_app, soma_platform;

GRANT USAGE ON SCHEMA public TO soma_app, soma_platform;
