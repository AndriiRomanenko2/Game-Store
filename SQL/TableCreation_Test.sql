-- =====================================================================
-- Інформаційна система «Магазин комп'ютерних ігор»
-- Повний скрипт: видалення старих таблиць + створення схеми + довідкові
-- дані (платформи) + індекси.
-- Можна запускати повторно (дублікатів не буде).
-- УВАГА: усі наявні дані в цих таблицях буде видалено!
-- =====================================================================

BEGIN;

-- ---------------------------------------------------------------------
-- 0. Видалення старих таблиць
-- ---------------------------------------------------------------------
DROP TABLE IF EXISTS
    Sales,
    Activation_Keys,
    Supplies,
    Suppliers,
    Customers,
    Game_Genres,
    Games,
    Platforms,
    Developers,
    Genres,
    Publishers
CASCADE;

-- ---------------------------------------------------------------------
-- 1. Видавці
-- ---------------------------------------------------------------------
CREATE TABLE Publishers (
    publisher_id  SERIAL PRIMARY KEY,
    name          VARCHAR(100) NOT NULL,
    country       VARCHAR(50),
    contact_email VARCHAR(100),
    website       VARCHAR(150),
    founded_date  DATE CHECK (founded_date BETWEEN DATE '1850-01-01' AND CURRENT_DATE)
);

-- ---------------------------------------------------------------------
-- 2. Розробники
-- ---------------------------------------------------------------------
CREATE TABLE Developers (
    developer_id SERIAL PRIMARY KEY,
    name         VARCHAR(100) NOT NULL UNIQUE,
    country      VARCHAR(50),
    founded_date DATE CHECK (founded_date BETWEEN DATE '1850-01-01' AND CURRENT_DATE)
);

-- ---------------------------------------------------------------------
-- 3. Жанри
-- ---------------------------------------------------------------------
CREATE TABLE Genres (
    genre_id    SERIAL PRIMARY KEY,
    name        VARCHAR(50) NOT NULL UNIQUE,
    description TEXT
);

-- ---------------------------------------------------------------------
-- 4. Платформи (довідник, менеджер може додавати нові через програму)
-- ---------------------------------------------------------------------
CREATE TABLE Platforms (
    platform_id   SERIAL PRIMARY KEY,
    name          VARCHAR(50) NOT NULL UNIQUE,
    platform_type VARCHAR(30) NOT NULL
        CHECK (platform_type IN ('ПК', 'Консоль'))
);

-- ---------------------------------------------------------------------
-- 5. Ігри
-- ---------------------------------------------------------------------
CREATE TABLE Games (
    game_id             SERIAL PRIMARY KEY,
    publisher_id        INT NOT NULL,
    developer_id        INT NOT NULL,
    title               VARCHAR(150) NOT NULL,
    description         TEXT,
    release_date        DATE,
    base_price          NUMERIC(10, 2) NOT NULL CHECK (base_price >= 0),
    system_requirements TEXT,
    age_rating          VARCHAR(5) NOT NULL DEFAULT '12+'
        CHECK (age_rating IN ('3+', '7+', '12+', '16+', '18+')),
    is_active           BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT fk_games_publisher FOREIGN KEY (publisher_id)
        REFERENCES Publishers (publisher_id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_games_developer FOREIGN KEY (developer_id)
        REFERENCES Developers (developer_id) ON DELETE RESTRICT ON UPDATE CASCADE
);

-- ---------------------------------------------------------------------
-- 6. Жанри ігор (зв'язок «багато до багатьох»)
-- ---------------------------------------------------------------------
CREATE TABLE Game_Genres (
    game_id  INT NOT NULL,
    genre_id INT NOT NULL,
    PRIMARY KEY (game_id, genre_id),
    CONSTRAINT fk_gg_game FOREIGN KEY (game_id)
        REFERENCES Games (game_id) ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT fk_gg_genre FOREIGN KEY (genre_id)
        REFERENCES Genres (genre_id) ON DELETE RESTRICT ON UPDATE CASCADE
);

-- ---------------------------------------------------------------------
-- 7. Постачальники
-- ---------------------------------------------------------------------
CREATE TABLE Suppliers (
    supplier_id    SERIAL PRIMARY KEY,
    company_name   VARCHAR(100) NOT NULL,
    contact_person VARCHAR(100),
    phone          VARCHAR(20),
    email          VARCHAR(100),
    country        VARCHAR(50),
    edrpou         VARCHAR(10),
    address        VARCHAR(200)
);

-- ---------------------------------------------------------------------
-- 8. Поставки (загальна вартість не зберігається, вона обчислюється через SUM)
-- ---------------------------------------------------------------------
CREATE TABLE Supplies (
    supply_id      SERIAL PRIMARY KEY,
    supplier_id    INT NOT NULL,
    supply_date    TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    invoice_number VARCHAR(50) NOT NULL UNIQUE,
    payment_status VARCHAR(20) NOT NULL DEFAULT 'Не оплачено'
        CHECK (payment_status IN ('Не оплачено', 'Частково', 'Оплачено')),
    comment        TEXT,
    CONSTRAINT fk_supplies_supplier FOREIGN KEY (supplier_id)
        REFERENCES Suppliers (supplier_id) ON DELETE RESTRICT ON UPDATE CASCADE
);

-- ---------------------------------------------------------------------
-- 9. Покупці
-- ---------------------------------------------------------------------
CREATE TABLE Customers (
    customer_id   SERIAL PRIMARY KEY,
    nickname      VARCHAR(50) NOT NULL,
    email         VARCHAR(100) NOT NULL UNIQUE,
    registered_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    country       VARCHAR(50),
    birth_date    DATE NOT NULL
        CHECK (birth_date BETWEEN DATE '1900-01-01' AND CURRENT_DATE),
    phone         VARCHAR(20)
);

-- ---------------------------------------------------------------------
-- 10. Ключі активації
-- ---------------------------------------------------------------------
CREATE TABLE Activation_Keys (
    key_id         SERIAL PRIMARY KEY,
    game_id        INT NOT NULL,
    supply_id      INT NOT NULL,
    platform_id    INT NOT NULL,
    key_code       VARCHAR(100) NOT NULL UNIQUE,
    purchase_price NUMERIC(10, 2) NOT NULL CHECK (purchase_price >= 0),
    status         VARCHAR(20) NOT NULL DEFAULT 'Доступний'
        CHECK (status IN ('Доступний', 'Проданий', 'Блокований')),
    region         VARCHAR(30) NOT NULL DEFAULT 'Global',
    expiry_date    DATE,
    CONSTRAINT fk_keys_game FOREIGN KEY (game_id)
        REFERENCES Games (game_id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_keys_supply FOREIGN KEY (supply_id)
        REFERENCES Supplies (supply_id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_keys_platform FOREIGN KEY (platform_id)
        REFERENCES Platforms (platform_id) ON DELETE RESTRICT ON UPDATE CASCADE
);

-- ---------------------------------------------------------------------
-- 11. Продажі (1 ключ = 1 продаж)
-- ---------------------------------------------------------------------
CREATE TABLE Sales (
    sale_id            SERIAL PRIMARY KEY,
    customer_id        INT NOT NULL,
    key_id             INT NOT NULL UNIQUE,
    sale_date          TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    sale_price         NUMERIC(10, 2) NOT NULL CHECK (sale_price >= 0),
    payment_method     VARCHAR(50) NOT NULL,
    discount_percent   NUMERIC(5, 2) NOT NULL DEFAULT 0
        CHECK (discount_percent BETWEEN 0 AND 100),
    transaction_number VARCHAR(50) UNIQUE,
    CONSTRAINT fk_sales_customer FOREIGN KEY (customer_id)
        REFERENCES Customers (customer_id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_sales_key FOREIGN KEY (key_id)
        REFERENCES Activation_Keys (key_id) ON DELETE RESTRICT ON UPDATE CASCADE
);

-- ---------------------------------------------------------------------
-- Початкові дані довідника платформ
-- ---------------------------------------------------------------------
INSERT INTO Platforms (name, platform_type) VALUES
    ('Steam',            'ПК'),
    ('Epic Games Store', 'ПК'),
    ('GOG',              'ПК'),
    ('EA App',           'ПК'),
    ('Ubisoft Connect',  'ПК'),
    ('Battle.net',       'ПК'),
    ('PlayStation',      'Консоль'),
    ('Xbox',             'Консоль'),
    ('Nintendo',         'Консоль')
ON CONFLICT (name) DO NOTHING;

-- ---------------------------------------------------------------------
-- Індекси для пошуку, фільтрації та статистик
-- ---------------------------------------------------------------------
CREATE INDEX idx_games_title         ON Games (title);
CREATE INDEX idx_games_publisher     ON Games (publisher_id);
CREATE INDEX idx_games_developer     ON Games (developer_id);
CREATE INDEX idx_keys_game_status    ON Activation_Keys (game_id, status);
CREATE INDEX idx_keys_supply         ON Activation_Keys (supply_id);
CREATE INDEX idx_keys_platform       ON Activation_Keys (platform_id);
CREATE INDEX idx_supplies_supplier   ON Supplies (supplier_id);
CREATE INDEX idx_sales_customer      ON Sales (customer_id);
CREATE INDEX idx_sales_date          ON Sales (sale_date);

COMMIT; 