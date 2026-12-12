# CLAUDE.md — Instrucciones para el agente de IA

Proyecto: **Gestor de contactos HNC** (ejercicio del Área de TI). Monolito: API en ASP.NET Core 8 + SQL Server
(Entity Framework Core + Identity), con la interfaz React (Vite) compilada y servida desde `backend/wwwroot`.

## Estructura
- `backend/` — API, reglas de negocio, base de datos y archivos estáticos. Namespace `ContactosHNC`.
  - `Controllers/` (`AuthController`, `ContactosApiController`), `Services/` (`ValidadorPeru`, `FotoService`),
    `Data/` (`AppDbContext`, `DbSeeder`), `Models/`, `Migrations/`.
- `frontend/` — React + Vite. `npm run build` escribe en `backend/wwwroot`.
- `tests/ContactosHNC.Tests/` — pruebas xUnit de `ValidadorPeru` y `FotoService`.
- `docs/` — registro de trabajo con IA, pruebas manuales y guía de Git.

## Reglas de trabajo
- Cambios **pequeños**: una cosa por vez, para poder hacer un commit por cambio.
- **Explica** qué hiciste y por qué. No agregues librerías sin justificarlo.
- Toda validación se hace **en el servidor** (`ValidadorPeru` y `ContactosApiController`). La pantalla solo ayuda.
- **Nunca** escribas claves, contraseñas ni cadenas de conexión reales en archivos del repositorio.
  Van en user-secrets; el ejemplo está en `backend/secrets.example.json`.
- No reescribas el historial de Git (`rebase`, `push --force`, `commit --amend` sobre commits ya subidos).
- Después de cada cambio, indica **cómo verificarlo** (prueba unitaria o paso manual).
- No des por probado lo que no se ejecutó: si no pudiste compilar o correr las pruebas, dilo.

## Reglas de negocio (fuente de verdad: README, sección 2)
- DNI: exactamente 8 dígitos ASCII. Único **por usuario** (índice único `OwnerId + Dni` en la base de datos).
- Teléfono peruano: móvil de 9 dígitos que empieza con 9; fijo con código de ciudad (Lima 01 + 7 dígitos;
  provincias 0 + código 41–84 + 6 dígitos). `812345678` es inválido. Se guarda normalizado.
- Un contacto debe tener al menos un teléfono o un correo (máximo 5 de cada uno).
- Foto: obligatoria al crear; solo JPG/PNG, máximo 2 MB, validando el contenido real (firma del archivo).

## Seguridad (no negociable)
- Contraseñas con hash (ASP.NET Core Identity), mínimo 10 caracteres, bloqueo tras 5 intentos fallidos.
- Todo requiere sesión por defecto (`FallbackPolicy`); solo lo marcado con `[AllowAnonymous]` es público.
- Anti-CSRF en toda petición que modifica datos (header `X-XSRF-TOKEN`).
- Fotos guardadas **fuera de `wwwroot`** (`App_Data/fotos`), con nombre generado por el servidor, servidas solo a su dueño.
- Cada usuario solo ve y modifica **sus** contactos (todas las consultas pasan por `Mios()`).
- Cookie de sesión HttpOnly + Secure, 30 días deslizantes; llaves de cifrado guardadas en `App_Data/keys`.

## Comandos
- Frontend: `cd frontend && npm install && npm run build`
- Backend: `cd backend && dotnet run` → https://localhost:49180
- Pruebas: `dotnet test` (desde la raíz del repositorio)
- Migraciones: en Development se aplican solas al arrancar (`Database.Migrate()`).

## Estilo
- C#: nombres claros, métodos cortos; la lógica de negocio pura va en `ValidadorPeru`, no en los controladores.
- Commits en español, formato: `tipo: qué cambió` (feat, fix, test, docs, chore).
