# ApiGeoCodificador

Microservicios en .NET Core 3.1 con SQL Server y RabbitMQ para geocodificación usando OpenStreetMap (Nominatim).

Levantar:
```bash
docker-compose up --build
```

API:
- POST http://localhost:5000/geolocalizar
- GET  http://localhost:5000/geocodificar?id=<id>

RabbitMQ management: http://localhost:15672 (guest/guest)
SQL Server: localhost,1433 (sa / Your_strong_password123)
