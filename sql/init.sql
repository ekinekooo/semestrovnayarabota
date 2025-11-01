-- ŞEMA
CREATE TABLE IF NOT EXISTS hotels (
  id           SERIAL PRIMARY KEY,
  name         TEXT        NOT NULL,
  city         TEXT        NOT NULL,
  stars        INT         NOT NULL DEFAULT 3,
  image_url    TEXT        NULL
);

CREATE TABLE IF NOT EXISTS room_types (
  id              SERIAL PRIMARY KEY,
  hotel_id        INT         NOT NULL REFERENCES hotels(id) ON DELETE CASCADE,
  name            TEXT        NOT NULL,
  capacity        INT         NOT NULL,
  price_per_night NUMERIC(10,2) NOT NULL,
  quantity        INT         NOT NULL
);

CREATE TABLE IF NOT EXISTS users (
  id            SERIAL PRIMARY KEY,
  email         TEXT        NOT NULL UNIQUE,
  password_hash TEXT        NOT NULL,
  role          TEXT        NOT NULL DEFAULT 'customer'
);

CREATE TABLE IF NOT EXISTS bookings (
  id          SERIAL PRIMARY KEY,
  hotel_id    INT     NOT NULL REFERENCES hotels(id) ON DELETE CASCADE,
  roomtype_id INT     NOT NULL REFERENCES room_types(id) ON DELETE CASCADE,
  user_id     INT     NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  checkin     DATE    NOT NULL,
  checkout    DATE    NOT NULL,
  rooms       INT     NOT NULL,
  fullname    TEXT    NOT NULL,
  email       TEXT    NOT NULL,
  total_price NUMERIC(10,2) NOT NULL,
  status      TEXT    NOT NULL DEFAULT 'confirmed',
  created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);
