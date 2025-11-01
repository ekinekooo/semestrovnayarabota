Учебный проект, демонстрирующий базовый функционал современного веб-приложения без внешних веб-фреймворков: собственный web-сервер на HttpListener, мини-MVC, шаблонизатор, ORM и админ-панель. Тематика — сервис бронирования отелей.

1. Технологии

.NET 9 / C#

HttpListener, собственный роутер

Шаблонизатор (переменные, #if/#unless, #each)

Своя мини-ORM + Repository<T> (CRUD)

БД: PostgreSQL

HTML/CSS/JS (без UI-библиотек)

Dockerfile, unit-тесты

2. Структура
   /Controllers // Mini-MVC контроллеры
   /Core // WebServer, Router, HttpResult, Auth, ErrorHandler
   /Domain // Модели: Hotel, RoomType, Booking, User
   /Orm // Db.cs, Repository.cs
   /Templating // TemplateEngine
   /Views // HTML-шаблоны
   /wwwroot // статические файлы (css/js/img)
   /sql // init.sql, seed.sql, indexes.sql
   Semestrovka.Tests // простые unit-тесты

3) Быстрый запуск (локально)

Требования: .NET SDK 9, PostgreSQL.

Создать БД и применить скрипты:

createdb travellite
psql travellite -f sql/init.sql
psql travellite -f sql/seed.sql
psql travellite -f sql/indexes.sql

Указать строку подключения (пример):

export PG_CS="Host=localhost;Port=5432;Database=travellite;Username=postgres;Password=YOURPASS;Pooling=true;Timeout=15;Command Timeout=30"

(macOS/Linux важно) Привязки сервера — только localhost/127.0.0.1:

export HTTP_PREFIXES="http://127.0.0.1:8080/;http://localhost:8080/"

Сборка и запуск:

dotnet build
dotnet run

Откройте: http://localhost:8080/

4. Запуск в Docker
   docker build -t semestrovka .
   docker run --rm -p 8080:8080 \
    -e PG_CS="Host=host.docker.internal;Port=5432;Database=travellite;Username=postgres;Password=YOURPASS;Pooling=true;Timeout=15;Command Timeout=30" \
    -e HTTP_PREFIXES="http://+:8080/" \
    semestrovka

На macOS/Windows для доступа к локальной БД из контейнера используйте host.docker.internal.

5. Демо-данные и доступ

После seed.sql добавлены тестовые отели, базовые пользователи и номера.

Если нужен админ вручную:

insert into users (email, password_hash, full_name, role)
values ('admin@example.com', crypt('admin123', gen_salt('bf')), 'Admin', 'admin');

(Если не используете crypt, сохраните хэш по своей схеме.)

6. Основные маршруты

Публичные:

GET / — главная

GET /hotels — список отелей

GET /hotels/{id} — карточка отеля (галерея, список номеров)

Аутентификация:

GET /auth/login, POST /auth/login

GET /auth/register, POST /auth/register

GET /auth/logout

Бронирование (для авторизованных):

GET /booking/new?hotelId={hid}&roomTypeId={rid} — форма

POST /booking/create — создание

GET /bookings — мои бронирования

GET/POST /booking/cancel/{id} — отмена

Admin (роль admin):

GET /admin — дашборд

GET /admin/hotels — отели

GET /admin/hotels/new, POST /admin/hotels/create

GET /admin/hotels/edit/{id}, POST /admin/hotels/update/{id}

GET /admin/hotels/{id}/rooms — список номеров

GET /admin/hotels/{id}/rooms/new — форма

GET /admin/hotels/{hid}/rooms/edit/{rid} — редактирование

GET /admin/hotels/{hid}/rooms/delete/{rid} — удалить

POST /admin/rooms/save — создать/обновить номер

API (AJAX):

GET /api/availability?hotelId=&roomTypeId=&checkin=&checkout= — проверка наличия

Служебные:

GET /\_\_test — health-probe (OK)

7. Шаблонизатор

Возможности:

Вставка переменных: {{Title}}

Условия: {{#if X}}...{{/if}}, {{#unless X}}...{{/unless}}

Циклы: {{#each Items}} ... {{/each}}

Вёрстка хранится в /Views, общий лэйаут — /Views/layout.html

Статика — /wwwroot (css, js, изображения)

8. ORM и репозиторий

Orm/Db.cs — тонкая обёртка над Npgsql

Orm/Repository.cs — универсальный CRUD (FindAsync, InsertAsync, UpdateAsync, DeleteAsync, QueryAsync)

Модели в /Domain с атрибутами сопоставления полям БД

9. Тесты
   dotnet test

Включены базовые тесты для Router, HttpResult, TemplateEngine.
При необходимости добавьте быстрый smoke-тест для Repository (Insert/Find/Update/Delete).

10. Валидация и AJAX

Клиент:

wwwroot/js/site.js: проверки e-mail и имени (2 регулярных выражения), проверка дат

Попап выбора гостей, защита формы поиска

Сервер:

В админ-формах проверка обязательных полей, базовая нормализация

AJAX:

На карточке отеля/в форме бронирования можно включить проверку доступности номера при изменении дат через fetch на /api/availability и обновлять сообщение без перезагрузки.

11. Известные моменты

Привязки HttpListener на macOS/Linux должны быть 127.0.0.1/localhost (wildcard http://\*/ не работает без доп. прав).

Статика отдается из wwwroot; при отсутствии картинок предусмотрены запасные изображения (/img/stock-hotels, /img/stock-room).

Пароли/хэши в демо-данных упростены для учебных целей.

Быстрые команды

# миграции

psql travellite -f sql/init.sql && psql travellite -f sql/seed.sql && psql travellite -f sql/indexes.sql

# запуск (локально)

export PG_CS="Host=localhost;Port=5432;Database=travellite;Username=postgres;Password=YOURPASS"
export HTTP_PREFIXES="http://127.0.0.1:8080/;http://localhost:8080/"
dotnet run

# тесты

dotnet test
