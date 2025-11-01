-- HOTELS
CREATE INDEX IF NOT EXISTS idx_hotels_city ON hotels(city);

-- ROOM_TYPES
CREATE INDEX IF NOT EXISTS idx_room_types_hotel ON room_types(hotel_id);

-- BOOKINGS
CREATE INDEX IF NOT EXISTS idx_bookings_user ON bookings(user_id);
CREATE INDEX IF NOT EXISTS idx_bookings_roomtype ON bookings(roomtype_id);
CREATE INDEX IF NOT EXISTS idx_bookings_roomtype_dates
  ON bookings(roomtype_id, checkin, checkout);

-- USERS
CREATE UNIQUE INDEX IF NOT EXISTS idx_users_email_uniq ON users(email);
