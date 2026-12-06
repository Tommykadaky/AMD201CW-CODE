-- Runs once, when the Postgres container is created for the first time
-- One database per service (database-per-service)
CREATE DATABASE identity_db;
CREATE DATABASE garden_db;
CREATE DATABASE reminder_db;
CREATE DATABASE notification_db;
CREATE DATABASE ai_db;
CREATE DATABASE forum_db;
CREATE DATABASE sensor_db;