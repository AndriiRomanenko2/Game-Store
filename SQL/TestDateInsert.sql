-- =====================================================================
-- Інформаційна система «Магазин комп’ютерних ігор»
-- Скрипт 2: тестові дані (потребує таблиць зі скрипта створення схеми).
-- УВАГА: видаляє ВСІ дані з усіх таблиць і наповнює їх заново.
-- Можна запускати повторно. Усі дані умовні (тестові).
-- =====================================================================

BEGIN;

-- ---------------------------------------------------------------------
-- 0. Очищення всіх таблиць
-- ---------------------------------------------------------------------
TRUNCATE Sales, Activation_Keys, Supplies, Suppliers, Customers,
         Game_Genres, Games, Genres, Developers, Publishers, Platforms
RESTART IDENTITY;

-- ---------------------------------------------------------------------
-- 1. Платформи (довідник)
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
    ('Nintendo',         'Консоль');

-- ---------------------------------------------------------------------
-- 2. Видавці (10-й без ігор: можна видаляти під час демонстрації)
-- ---------------------------------------------------------------------
INSERT INTO Publishers (name, country, contact_email, website, founded_date) VALUES
    ('CD Projekt',                  'Польща',  'info@cdprojekt.com',          'https://www.cdprojekt.com',          DATE '1994-05-01'),
    ('Bethesda Softworks',          'США',     'info@bethesda.net',           'https://bethesda.net',               DATE '1986-06-28'),
    ('Ubisoft',                     'Франція', 'info@ubisoft.com',            'https://www.ubisoft.com',            DATE '1986-03-28'),
    ('Electronic Arts',             'США',     'info@ea.com',                 'https://www.ea.com',                 DATE '1982-05-27'),
    ('Valve',                       'США',     'info@valvesoftware.com',      'https://www.valvesoftware.com',      DATE '1996-08-24'),
    ('Rockstar Games',              'США',     'info@rockstargames.com',      'https://www.rockstargames.com',      DATE '1998-12-01'),
    ('Bandai Namco Entertainment',  'Японія',  'info@bandainamcoent.com',     'https://www.bandainamcoent.com',     DATE '2006-03-31'),
    ('GSC Game World',              'Україна', 'info@gsc-game.com',           'https://www.gsc-game.com',           DATE '1995-07-01'),
    ('Larian Studios',              'Бельгія', 'info@larian.com',             'https://larian.com',                 DATE '1996-01-01'),
    ('Paradox Interactive',         'Швеція',  'info@paradoxinteractive.com', 'https://www.paradoxinteractive.com', DATE '1999-01-01');

-- ---------------------------------------------------------------------
-- 3. Розробники (11-й без ігор)
-- ---------------------------------------------------------------------
INSERT INTO Developers (name, country, founded_date) VALUES
    ('CD Projekt Red',        'Польща',            DATE '2002-02-01'),
    ('Bethesda Game Studios', 'США',               DATE '2001-06-20'),
    ('Ubisoft Montréal',      'Канада',            DATE '1997-04-01'),
    ('DICE',                  'Швеція',            DATE '1992-05-01'),
    ('Valve',                 'США',               DATE '1996-08-24'),
    ('Rockstar North',        'Велика Британія',   DATE '1987-01-01'),
    ('FromSoftware',          'Японія',            DATE '1986-11-01'),
    ('GSC Game World',        'Україна',           DATE '1995-07-01'),
    ('Larian Studios',        'Бельгія',           DATE '1996-01-01'),
    ('BioWare',               'Канада',            DATE '1995-02-01'),
    ('Remedy Entertainment',  'Фінляндія',         DATE '1995-08-18');

-- ---------------------------------------------------------------------
-- 4. Жанри (9-й без ігор)
-- ---------------------------------------------------------------------
INSERT INTO Genres (name, description) VALUES
    ('RPG',                 'Рольові ігри з розвитком персонажа та сюжетом'),
    ('Екшн',                'Динамічні ігри з акцентом на бої та реакцію'),
    ('Шутер',               'Ігри зі стрільбою від першої або третьої особи'),
    ('Пригоди',             'Ігри з історією, дослідженням і розгадуванням загадок'),
    ('Відкритий світ',      'Ігри з великим світом без жорсткої послідовності місій'),
    ('Survival',            'Виживання в ворожому середовищі'),
    ('Головоломка',         'Ігри на логіку та кмітливість'),
    ('Покрокова стратегія', 'Тактичні ігри з покроковою системою боїв'),
    ('Освітні',             'Навчальні та розвиваючі ігри');

-- ---------------------------------------------------------------------
-- 5. Ігри (гра №6 не має ключів і неактивна: її можна видаляти)
-- ---------------------------------------------------------------------
INSERT INTO Games (publisher_id, developer_id, title, description, release_date,
                   base_price, system_requirements, age_rating, is_active) VALUES
    (1, 1,  'The Witcher 3: Wild Hunt',
            'Рольова гра з відкритим світом про відьмака Геральта з Рівії.',
            DATE '2015-05-19',  599.00, 'Windows 10, 8 ГБ ОЗП, GeForce GTX 770, 50 ГБ на диску', '18+', TRUE),
    (1, 1,  'Cyberpunk 2077',
            'Рольовий бойовик з відкритим світом у футуристичному місті Найт-Сіті.',
            DATE '2020-12-10', 1299.00, 'Windows 10, 12 ГБ ОЗП, GeForce GTX 1060, 70 ГБ на диску', '18+', TRUE),
    (2, 2,  'The Elder Scrolls V: Skyrim',
            'Фентезійна рольова гра з відкритим світом у суворій північній провінції.',
            DATE '2011-11-11',  799.00, 'Windows 10, 8 ГБ ОЗП, GeForce GTX 470, 12 ГБ на диску', '18+', TRUE),
    (2, 2,  'Starfield',
            'Космічна рольова гра про дослідження галактики.',
            DATE '2023-09-06', 1999.00, 'Windows 10, 16 ГБ ОЗП, GeForce GTX 1070 Ti, 125 ГБ на диску', '16+', TRUE),
    (3, 3,  'Assassin’s Creed Origins',
            'Пригодницький екшн у Стародавньому Єгипті.',
            DATE '2017-10-27',  899.00, 'Windows 10, 8 ГБ ОЗП, GeForce GTX 760, 50 ГБ на диску', '18+', TRUE),
    (4, 4,  'Battlefield 2042',
            'Масштабний мультиплеєрний шутер від першої особи.',
            DATE '2021-11-19', 1099.00, 'Windows 10, 8 ГБ ОЗП, GeForce GTX 1050 Ti, 100 ГБ на диску', '16+', FALSE),
    (5, 5,  'Half-Life 2',
            'Науково-фантастичний шутер від першої особи з головоломками на основі фізики.',
            DATE '2004-11-16',  349.00, 'Windows 10, 4 ГБ ОЗП, відеокарта з підтримкою DirectX 9, 6 ГБ на диску', '16+', TRUE),
    (5, 5,  'Portal 2',
            'Кооперативна головоломка з порталами та фізикою.',
            DATE '2011-04-18',  349.00, 'Windows 10, 4 ГБ ОЗП, відеокарта з підтримкою DirectX 9, 8 ГБ на диску', '12+', TRUE),
    (6, 6,  'Grand Theft Auto V',
            'Екшн з відкритим світом у вигаданому штаті Сан-Андреас.',
            DATE '2013-09-17',  999.00, 'Windows 10, 8 ГБ ОЗП, GeForce GTX 660, 120 ГБ на диску', '18+', TRUE),
    (7, 7,  'Elden Ring',
            'Рольовий екшн з відкритим світом у похмурому фентезійному всесвіті.',
            DATE '2022-02-25', 1799.00, 'Windows 10, 12 ГБ ОЗП, GeForce GTX 1060, 60 ГБ на диску', '16+', TRUE),
    (7, 7,  'Dark Souls III',
            'Складний рольовий екшн у похмурому фентезійному світі.',
            DATE '2016-03-24',  799.00, 'Windows 10, 8 ГБ ОЗП, GeForce GTX 750 Ti, 25 ГБ на диску', '16+', TRUE),
    (8, 8,  'S.T.A.L.K.E.R.: Shadow of Chernobyl',
            'Шутер з елементами виживання в Зоні відчуження.',
            DATE '2007-03-20',  299.00, 'Windows 10, 4 ГБ ОЗП, відеокарта з підтримкою DirectX 9, 6 ГБ на диску', '16+', TRUE),
    (8, 8,  'S.T.A.L.K.E.R. 2: Heart of Chornobyl',
            'Шутер від першої особи з відкритим світом у Чорнобильській Зоні відчуження.',
            DATE '2024-11-20', 1999.00, 'Windows 10, 16 ГБ ОЗП, GeForce GTX 1060, 150 ГБ на диску', '18+', TRUE),
    (9, 9,  'Baldur’s Gate 3',
            'Рольова гра з покроковими боями за мотивами світу Dungeons & Dragons.',
            DATE '2023-08-03', 1699.00, 'Windows 10, 8 ГБ ОЗП, GeForce GTX 970, 150 ГБ на диску', '18+', TRUE),
    (4, 10, 'Mass Effect Legendary Edition',
            'Збірка трьох частин космічної рольової саги.',
            DATE '2021-05-14', 1099.00, 'Windows 10, 8 ГБ ОЗП, GeForce GTX 760, 120 ГБ на диску', '18+', TRUE);

-- ---------------------------------------------------------------------
-- 6. Жанри ігор
-- ---------------------------------------------------------------------
INSERT INTO Game_Genres (game_id, genre_id) VALUES
    (1, 1), (1, 4), (1, 5),
    (2, 1), (2, 2), (2, 5),
    (3, 1), (3, 5),
    (4, 1), (4, 4), (4, 5),
    (5, 2), (5, 4), (5, 5),
    (6, 2), (6, 3),
    (7, 3), (7, 4),
    (8, 4), (8, 7),
    (9, 2), (9, 4), (9, 5),
    (10, 1), (10, 2), (10, 5),
    (11, 1), (11, 2),
    (12, 3), (12, 5), (12, 6),
    (13, 3), (13, 5), (13, 6),
    (14, 1), (14, 4), (14, 8),
    (15, 1), (15, 2), (15, 3);

-- ---------------------------------------------------------------------
-- 7. Постачальники
-- ---------------------------------------------------------------------
INSERT INTO Suppliers (company_name, contact_person, phone, email, country, edrpou, address) VALUES
    ('ТОВ «Кей-Трейд Україна»',  'Олена Коваленко', '+380443001001', 'sales@ktrade.example.com',        'Україна', '41234567', 'м. Київ, вул. Хрещатик, 22'),
    ('GameKeys Europe GmbH',     'Markus Weber',    '+493012345678', 'b2b@gamekeys-eu.example.com',     'Німеччина', NULL,     'Berlin, Friedrichstrasse 100'),
    ('ТОВ «Діджитал Сторс»',     'Ірина Мельник',   '+380323002002', 'orders@digitalstores.example.com', 'Україна', '38765432', 'м. Львів, вул. Городоцька, 50'),
    ('PlayCodes Poland Sp. z o.o.', 'Piotr Nowak',  '+48221234567',  'hello@playcodes.example.com',     'Польща',  NULL,       'Warszawa, ul. Marszalkowska 10');

-- ---------------------------------------------------------------------
-- 8. Поставки
-- ---------------------------------------------------------------------
INSERT INTO Supplies (supplier_id, supply_date, invoice_number, payment_status, comment) VALUES
    (1, TIMESTAMP '2026-09-01 10:15:00', 'INV-2026-0901', 'Оплачено',    'Перша партія ігор для ПК'),
    (2, TIMESTAMP '2026-09-08 12:30:00', 'INV-2026-0908', 'Оплачено',    'Ключі Steam, регіон Global'),
    (3, TIMESTAMP '2026-09-15 09:45:00', 'INV-2026-0915', 'Оплачено',    NULL),
    (4, TIMESTAMP '2026-09-22 14:20:00', 'INV-2026-0922', 'Частково',    'Консольні ключі, оплачено 50%'),
    (1, TIMESTAMP '2026-09-29 11:00:00', 'INV-2026-0929', 'Оплачено',    NULL),
    (2, TIMESTAMP '2026-10-02 16:10:00', 'INV-2026-1002', 'Не оплачено', 'Очікує оплати до середини жовтня');

-- ---------------------------------------------------------------------
-- 9. Покупці
-- ---------------------------------------------------------------------
INSERT INTO Customers (nickname, email, registered_at, country, birth_date, phone) VALUES
    ('ShadowWolf',    'shadowwolf@example.com',    TIMESTAMP '2025-02-10 12:00:00', 'Україна',  DATE '2001-03-14', '+380501110001'),
    ('NeoGamer',      'neogamer@example.com',      TIMESTAMP '2025-03-22 15:30:00', 'Україна',  DATE '1998-11-02', '+380671110002'),
    ('DragonSlayer',  'dragonslayer@example.com',  TIMESTAMP '2025-05-05 18:10:00', 'Польща',   DATE '1995-07-21', '+48501110003'),
    ('PixelQueen',    'pixelqueen@example.com',    TIMESTAMP '2025-06-18 09:20:00', 'Україна',  DATE '2003-01-30', '+380931110004'),
    ('IronMike',      'ironmike@example.com',      TIMESTAMP '2025-08-01 20:45:00', 'Німеччина', DATE '1990-09-09', '+491511100005'),
    ('LunaPlay',      'lunaplay@example.com',      TIMESTAMP '2025-09-12 11:05:00', 'Україна',  DATE '2000-12-25', '+380631110006'),
    ('CyberFox',      'cyberfox@example.com',      TIMESTAMP '2025-11-03 14:40:00', 'Україна',  DATE '2005-04-17', '+380991110007'),
    ('StalkerUA',     'stalkerua@example.com',     TIMESTAMP '2026-01-15 19:25:00', 'Україна',  DATE '1993-06-06', '+380501110008'),
    ('RetroBoy',      'retroboy@example.com',      TIMESTAMP '2026-02-27 10:50:00', 'Чехія',    DATE '1987-02-18', '+420601110009'),
    ('NightOwl',      'nightowl@example.com',      TIMESTAMP '2026-04-09 22:15:00', 'Україна',  DATE '1999-08-08', '+380671110010'),
    ('CrimsonKnight', 'crimsonknight@example.com', TIMESTAMP '2026-06-21 13:35:00', 'Канада',   DATE '1996-10-31', '+14165550111'),
    ('MiaStorm',      'miastorm@example.com',      TIMESTAMP '2026-08-30 16:00:00', 'Україна',  DATE '2002-05-19', '+380931110012');

-- ---------------------------------------------------------------------
-- 10. Ключі активації (коди генеруються детерміновано з md5)
--     Стовпці VALUES: поставка, гра, платформа, кількість, ціна закупівлі, регіон
-- ---------------------------------------------------------------------
INSERT INTO Activation_Keys (game_id, supply_id, platform_id, key_code,
                             purchase_price, status, region, expiry_date)
SELECT v.game_id,
       v.supply_id,
       p.platform_id,
       upper(substr(m.h, 1, 5) || '-' || substr(m.h, 6, 5) || '-' || substr(m.h, 11, 5)),
       v.price,
       'Доступний',
       v.region,
       NULL::date
FROM (VALUES
    -- Поставка 1 (Кей-Трейд Україна)
    (1,  1, 'Steam',           6,  360, 'Global'),
    (1,  1, 'GOG',             4,  360, 'Global'),
    (1,  2, 'Steam',           6,  800, 'Global'),
    (1,  3, 'Steam',           5,  480, 'Global'),
    (1, 12, 'Steam',           5,  170, 'Global'),
    (1,  7, 'Steam',           4,  200, 'Global'),
    (1,  8, 'Steam',           4,  200, 'Global'),
    -- Поставка 2 (GameKeys Europe)
    (2,  4, 'Steam',           5, 1300, 'Global'),
    (2, 10, 'Steam',           6, 1150, 'Global'),
    (2, 14, 'Steam',           6, 1100, 'Global'),
    (2, 14, 'GOG',             3, 1100, 'Global'),
    (2,  5, 'Ubisoft Connect', 5,  520, 'EU'),
    (2, 15, 'EA App',          4,  650, 'EU'),
    -- Поставка 3 (Діджитал Сторс)
    (3,  9, 'Epic Games Store',5,  600, 'Global'),
    (3, 11, 'Steam',           5,  480, 'Global'),
    (3, 13, 'Steam',           6, 1300, 'Global'),
    (3,  2, 'GOG',             4,  800, 'Global'),
    (3,  1, 'Epic Games Store',3,  360, 'Global'),
    -- Поставка 4 (PlayCodes Poland, консолі)
    (4,  9, 'PlayStation',     5,  620, 'EU'),
    (4,  9, 'Xbox',            4,  620, 'EU'),
    (4, 10, 'PlayStation',     4, 1200, 'EU'),
    (4, 10, 'Xbox',            3, 1200, 'EU'),
    (4,  2, 'PlayStation',     3,  820, 'EU'),
    (4, 14, 'PlayStation',     3, 1150, 'EU'),
    -- Поставка 5 (Кей-Трейд Україна)
    (5, 13, 'Steam',           5, 1280, 'Global'),
    (5,  3, 'Steam',           4,  480, 'Global'),
    (5, 12, 'GOG',             3,  170, 'Global'),
    (5, 11, 'Steam',           3,  470, 'Global'),
    (5,  7, 'Steam',           3,  200, 'Global'),
    -- Поставка 6 (GameKeys Europe, не оплачена)
    (6,  4, 'Steam',           4, 1280, 'Global'),
    (6, 15, 'EA App',          3,  650, 'EU'),
    (6, 14, 'Steam',           3, 1100, 'Global'),
    (6,  5, 'Ubisoft Connect', 3,  520, 'EU')
) AS v(supply_id, game_id, platform_name, qty, price, region)
JOIN Platforms p ON p.name = v.platform_name
CROSS JOIN LATERAL generate_series(1, v.qty) AS s(n)
CROSS JOIN LATERAL (
    SELECT md5(v.supply_id::text || '-' || v.game_id::text || '-' ||
               v.platform_name || '-' || s.n::text) AS h
) AS m
ORDER BY v.supply_id, v.game_id, v.platform_name, s.n;

-- ---------------------------------------------------------------------
-- 11. Продажі: беремо кожен 4-й ключ із перших 100 (разом 25 продажів)
--     sale_price = ціна гри до знижки; підсумок = sale_price * (1 - знижка/100)
-- ---------------------------------------------------------------------
WITH numbered AS (
    SELECT k.key_id, k.game_id,
           row_number() OVER (ORDER BY k.key_id) AS rn
    FROM Activation_Keys k
), picked AS (
    SELECT n.key_id, n.game_id,
           row_number() OVER (ORDER BY n.key_id) AS sn
    FROM numbered n
    WHERE n.rn <= 100 AND n.rn % 4 = 1
)
INSERT INTO Sales (customer_id, key_id, sale_date, sale_price,
                   payment_method, discount_percent, transaction_number)
SELECT ((p.sn - 1) % 12) + 1,
       p.key_id,
       TIMESTAMP '2026-10-05 10:00:00'
           + p.sn * INTERVAL '49 hours'
           + (p.sn % 7) * INTERVAL '13 minutes',
       g.base_price,
       (ARRAY['Картка', 'Google Pay', 'Apple Pay', 'PayPal'])[(p.sn % 4)::int + 1],
       (ARRAY[0, 0, 5, 10, 15])[(p.sn % 5)::int + 1],
       'TX-' || lpad(p.sn::text, 6, '0')
FROM picked p
JOIN Games g ON g.game_id = p.game_id;

-- Проданим ключам ставимо статус «Проданий»
UPDATE Activation_Keys
SET status = 'Проданий'
WHERE key_id IN (SELECT key_id FROM Sales);

-- Кілька доступних ключів блокуємо (для демонстрації статусу)
UPDATE Activation_Keys
SET status = 'Блокований'
WHERE key_id IN (
    SELECT key_id
    FROM (SELECT key_id,
                 row_number() OVER (ORDER BY key_id) AS rn
          FROM Activation_Keys
          WHERE status = 'Доступний') x
    WHERE rn % 25 = 0
);

-- Терміни дії: частина ключів діє до кінця 2027, частина скоро спливає
UPDATE Activation_Keys
SET expiry_date = DATE '2027-12-31'
WHERE status = 'Доступний' AND key_id % 9 = 0;

UPDATE Activation_Keys
SET expiry_date = DATE '2026-12-20'
WHERE status = 'Доступний' AND key_id % 20 = 3;

COMMIT;

-- ---------------------------------------------------------------------
-- Перевірка: кількість рядків у таблицях
-- ---------------------------------------------------------------------
SELECT 'Publishers' AS "Таблиця", COUNT(*) AS "Рядків" FROM Publishers
UNION ALL SELECT 'Developers',                       COUNT(*) FROM Developers
UNION ALL SELECT 'Genres',                           COUNT(*) FROM Genres
UNION ALL SELECT 'Platforms',                        COUNT(*) FROM Platforms
UNION ALL SELECT 'Games',                            COUNT(*) FROM Games
UNION ALL SELECT 'Game_Genres',                      COUNT(*) FROM Game_Genres
UNION ALL SELECT 'Suppliers',                        COUNT(*) FROM Suppliers
UNION ALL SELECT 'Supplies',                         COUNT(*) FROM Supplies
UNION ALL SELECT 'Customers',                        COUNT(*) FROM Customers
UNION ALL SELECT 'Activation_Keys (Доступний)',      COUNT(*) FROM Activation_Keys WHERE status = 'Доступний'
UNION ALL SELECT 'Activation_Keys (Проданий)',       COUNT(*) FROM Activation_Keys WHERE status = 'Проданий'
UNION ALL SELECT 'Activation_Keys (Блокований)',     COUNT(*) FROM Activation_Keys WHERE status = 'Блокований'
UNION ALL SELECT 'Sales',                            COUNT(*) FROM Sales;