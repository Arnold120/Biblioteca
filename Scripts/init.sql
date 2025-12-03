USE master;
GO

CREATE DATABASE GestionLibrosYPrestamos;
GO

USE GestionLibrosYPrestamos;
GO

CREATE TABLE Usuarios (
    UsuarioID INT IDENTITY(1,1) PRIMARY KEY,
    Nombre VARCHAR(150),
    Email VARCHAR(150) UNIQUE,
    Telefono VARCHAR(20),
    FechaRegistro DATE NOT NULL DEFAULT GETDATE()
);

CREATE TABLE Autores (
    AutorID INT IDENTITY(1,1) PRIMARY KEY,
    Nombre VARCHAR(150) NOT NULL,
    Nacionalidad VARCHAR(100),
    FechaNacimiento DATE,
    FechaFallecimiento DATE
);

CREATE TABLE Libros (
    LibroID INT IDENTITY(1,1) PRIMARY KEY,
    Titulo VARCHAR(200) NOT NULL,
    ISBN VARCHAR(20) UNIQUE NOT NULL,
    AnioPublicacion INT,
    Categoria VARCHAR(100),
    CantidadTotal INT NOT NULL DEFAULT 1,
    CantidadDisponible INT NOT NULL DEFAULT 1,
    AutorID INT NOT NULL,
    FOREIGN KEY (AutorID) REFERENCES Autores(AutorID)
);

CREATE TABLE Prestamos (
    PrestamoID INT IDENTITY(1,1) PRIMARY KEY,
    LibroID INT NOT NULL,
    UsuarioID INT NOT NULL,
    FechaPrestamo DATE NOT NULL DEFAULT GETDATE(),
    FechaLimite DATE NOT NULL,
    FechaDevolucion DATE,
    Estado VARCHAR(50) NOT NULL DEFAULT 'Prestado',
    FOREIGN KEY (LibroID) REFERENCES Libros(LibroID),
    FOREIGN KEY (UsuarioID) REFERENCES Usuarios(UsuarioID)
);