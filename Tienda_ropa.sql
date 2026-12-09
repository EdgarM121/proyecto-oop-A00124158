
DROP TABLE IF EXISTS ventas, productos, clientes, categorias CASCADE;

-- ===== TABLAS =====

-- Categorías de ropa
CREATE TABLE categorias (
    id     SERIAL PRIMARY KEY,
    nombre VARCHAR(50) NOT NULL UNIQUE
);

-- Productos (tabla principal)
CREATE TABLE productos (
    id           SERIAL PRIMARY KEY,
    nombre       VARCHAR(100) NOT NULL,
    codigo       VARCHAR(20)  NOT NULL UNIQUE,
    talla        VARCHAR(10)  NOT NULL CHECK (talla IN ('XS', 'S', 'M', 'L', 'XL', 'Única')),
    color        VARCHAR(30)  NOT NULL,
    precio       NUMERIC(10,2) NOT NULL CHECK (precio > 0),
    stock        INT          NOT NULL DEFAULT 0 CHECK (stock >= 0),
    categoria_id INT          NOT NULL REFERENCES categorias(id)
);

-- Clientes de la tienda
CREATE TABLE clientes (
    id       SERIAL PRIMARY KEY,
    nombre   VARCHAR(50)  NOT NULL,
    apellido VARCHAR(50)  NOT NULL,
    email    VARCHAR(100) NOT NULL UNIQUE,
    telefono VARCHAR(20),
    ciudad   VARCHAR(50)
);

-- Tabla intermedia (muchos a muchos): clientes <-> productos
CREATE TABLE ventas (
    id              SERIAL PRIMARY KEY,
    cliente_id      INT  NOT NULL REFERENCES clientes(id),
    producto_id     INT  NOT NULL REFERENCES productos(id),
    cantidad        INT  NOT NULL CHECK (cantidad > 0),
    precio_unitario NUMERIC(10,2) NOT NULL CHECK (precio_unitario > 0),
    fecha           DATE NOT NULL DEFAULT CURRENT_DATE
);

-- ===== DATOS =====

INSERT INTO categorias (nombre) VALUES
('Camisas'), ('Pantalones'), ('Vestidos'), ('Chaquetas'),
('Accesorios'), ('Faldas'), ('Ropa interior'), ('Deportiva');

INSERT INTO productos (nombre, codigo, talla, color, precio, stock, categoria_id) VALUES
('Camisa Oxford',      'CAM-001', 'M',     'Blanco', 1250.00, 15, 1),
('Falda Plisada',      'FAL-001', 'S',     'Gris',   1300.00,  9, 6),
('Jeans Slim',         'PAN-001', 'M',     'Azul',   1800.00, 12, 2),
('Pantalón Chino',     'PAN-002', 'L',     'Beige',  1600.00,  8, 2),
('Vestido Floral',     'VES-001', 'S',     'Rojo',   2200.00,  6, 3),
('Vestido de Noche',   'VES-002', 'M',     'Negro',  2800.00,  4, 3),
('Chaqueta de Cuero',  'CHA-001', 'L',     'Negro',  4500.00,  3, 4),
('Chaqueta Jean',      'CHA-002', 'M',     'Azul',   2600.00,  5, 4),
('Gorra Clásica',      'ACC-001', 'Única', 'Negro',   650.00, 20, 5),
('Cinturón de Cuero',  'ACC-002', 'Única', 'Marrón',  900.00, 14, 5);

INSERT INTO clientes (nombre, apellido, email, telefono, ciudad) VALUES
('Ana',    'Pérez',     'ana.perez@mail.com',     '809-555-0101', 'Santo Domingo'),
('Luis',   'Gómez',     'luis.gomez@mail.com',    '809-555-0102', 'Santiago'),
('María',  'Rodríguez', 'maria.rod@mail.com',     '809-555-0103', 'Santo Domingo'),
('Carlos', 'Díaz',      'carlos.diaz@mail.com',   '809-555-0104', 'La Vega'),
('Laura',  'Santos',    'laura.santos@mail.com',  '809-555-0105', 'San Cristóbal'),
('Pedro',  'Almonte',   'pedro.almonte@mail.com', '809-555-0106', 'Santiago'),
('Sofía',  'Reyes',     'sofia.reyes@mail.com',   '809-555-0107', 'Santo Domingo'),
('Jorge',  'Medina',    'jorge.medina@mail.com',  '809-555-0108', 'Puerto Plata');

INSERT INTO ventas (cliente_id, producto_id, cantidad, precio_unitario, fecha) VALUES
(1,  1, 2, 1250.00, '2026-10-02'),
(1,  9, 1,  650.00, '2026-10-02'),
(2,  3, 1, 1800.00, '2026-10-08'),
(2,  5, 1, 2200.00, '2026-10-15'),
(3,  7, 1, 4500.00, '2026-10-20'),
(3, 10, 2,  900.00, '2026-11-01'),
(4,  5, 2, 2200.00, '2026-11-03'),
(4,  4, 1, 1600.00, '2026-11-10'),
(5,  1, 1, 1250.00, '2026-11-12'),
(6,  3, 2, 1800.00, '2026-11-18'),
(6,  9, 3,  650.00, '2026-11-22'),
(7,  6, 1, 2800.00, '2026-12-01');

