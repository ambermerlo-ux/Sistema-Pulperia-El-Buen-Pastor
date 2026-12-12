# Pulpería El Buen Pastor — Sistema de Información Web

Sistema web desarrollado en **ASP.NET Core MVC** con **Entity Framework Core** y **SQL Server**, desplegado mediante contenedor **Docker** en **Render** para la gestión operativa de la Pulpería El Buen Pastor.

## URL en Producción
- **Aplicación web:** https://sistema-pulperia-el-buen-pastor.onrender.com

## Módulos Principales
- **Panel (Dashboard):** Indicadores clave (ventas del día, unidades de entrada/salida y saldo fiado pendiente) y accesos directos.
- **Ventas:** Registro de ventas al contado y al fiado con cálculo de totales, descuentos, validación de existencias y descuento automático de inventario.
- **Inventario y Catálogo:** Gestión de productos y categorías, filtros por código/nombre/categoría y alerta de stock mínimo.
- **Entradas y Salidas de Inventario:** Registro de movimientos de entrada, ajustes y salidas con motivo y trazabilidad.
- **Clientes y Fiados y Abonos:** Registro y control de estado de clientes, seguimiento de saldos pendientes y registro de abonos.
- **Reportes:** Consultas filtrables de ventas e inventario con opción de impresión / exportación a PDF.
- **Usuarios y Roles:** Control de acceso por rol (`Administrador` y `Vendedor / Cajero`).

## Stack Tecnológico
- **Backend:** C#, ASP.NET Core MVC, Entity Framework Core
- **Frontend:** Razor Views (`.cshtml`), HTML5, CSS3, Bootstrap, JavaScript
- **Base de Datos:** Microsoft SQL Server
- **Despliegue:** Docker + Render

## Flujo de Trabajo en GitHub
- `main`: Rama estable y desplegada en producción (`sprint-5` a `sprint-8`).
- `develop`: Rama de integración de funcionalidades.
- `dev/nombre-apellido`: Ramas individuales de trabajo fusionadas mediante Pull Request.

## Seguridad y Configuración
Las cadenas de conexión y credenciales sensibles no se almacenan en el repositorio; se configuran mediante variables de entorno en el servidor (por ejemplo, `ConnectionStrings__DefaultConnection` y `ASPNETCORE_ENVIRONMENT=Production`).

## Autora
- **Melany Kristel Bueso Gálvez** — Ingeniería en Infotecnología (UJCV)
