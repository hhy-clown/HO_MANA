-- Выполнить один раз в pgAdmin Query Tool, подключившись к базе postgres.
-- CREATE DATABASE нельзя выполнять внутри транзакции.
CREATE DATABASE "HotelManagerDB"
    WITH OWNER = postgres
    ENCODING = 'UTF8';
