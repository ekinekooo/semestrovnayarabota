INSERT INTO hotels (name, city, stars, image_url) VALUES
('Grand City Hotel','Kazan',4,'/img/h1.jpg'),
('Buyuk Ankara','Ankara',5,'/img/h2.jpg'),
('Seaside Resort','Antalya',5,'/img/h3.jpg');

INSERT INTO room_types (hotel_id, name, capacity, price_per_night, quantity) VALUES
(1,'Standart',2,80.00,15),
(1,'Deluxe',3,120.00,8),
(2,'dev suit',5,100.00,5),
(3,'Standart',2,120.00,20);

INSERT INTO users (email, password_hash, role) VALUES
('user@example.com', '$2a$11$CwTycUXWue0Thq9StjUM0uJ8u8aH0cR0mC5m1Yv5V3k0r1Xg7Yd1S', 'customer'); 
