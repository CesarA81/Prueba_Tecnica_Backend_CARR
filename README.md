# Productos & Inventario (.NET 8 + SQL + Docker)

**Autor:** César Augusto Ramírez  
**Fecha:** 2025-08-26

Implementé dos microservicios que se comunican por HTTP:
- ProductsService: catálogo (crear/obtener/listar)
- InventoryService: inventario y compra (descuenta stock).

## Ejecutar
1. Copia `.env.example` a `.env` y ajusta variables.
2. `docker compose up --build`
3. Swagger: http://localhost:8080/swagger y http://localhost:8081/swagger

Todos los requests: `X-Api-Key` y `application/vnd.api+json`.
