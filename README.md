# Gestor de contactos HNC

Sistema web para gestionar los contactos (clientes y proveedores) de una pequeña empresa: crear, ver, buscar, editar y eliminar,
con inicio de sesión persistente, validaciones en el servidor y foto por contacto.

**Stack:** ASP.NET Core 8 (API) · Entity Framework Core · SQL Server/LocalDB · ASP.NET Core Identity · React + Vite.

## 1. Cómo levantarlo (paso a paso)

**Requisitos:** .NET SDK 8 o superior (`dotnet --version`), Node.js 18+ (`node --version`) y SQL Server o SQL Server LocalDB (viene con Visual Studio).

1. **Clonar** el repositorio y entrar a la carpeta:
   ```
   git clone <URL-del-repositorio>
   cd <carpeta>
   ```
2. **Certificado HTTPS de desarrollo** (una sola vez; la cookie de sesión solo viaja por HTTPS):
   ```
   dotnet dev-certs https --trust
   ```
3. **Usuario de prueba** (no hay usuarios por defecto ni claves en el repositorio). Usa `backend/secrets.example.json` como guía:
   ```
   cd backend
   dotnet user-secrets set "SeedUser:Email" "admin@hnc.local"
   dotnet user-secrets set "SeedUser:Password" "<tu clave>"
   cd ..
   ```
   La clave debe tener **mínimo 10 caracteres, con mayúscula, minúscula, número y un símbolo** (por ejemplo `Hnc-Prueba-2026`). Si no cumple, el usuario no se crea y verás un aviso en la consola.
4. **Base de datos.** La cadena de conexión por defecto (LocalDB, base `ContactosHNC`) está en `backend/appsettings.json` y no contiene secretos.
   En **Development la base y las tablas se crean solas al arrancar** (`Database.Migrate()` aplica la migración incluida en `backend/Migrations`) y ahí mismo se crea el usuario de prueba.
   Si usas otro SQL Server, define `ConnectionStrings:Default` con `dotnet user-secrets set` (nunca en el repositorio).
   Alternativa manual: `dotnet ef database update --project backend` (necesita la herramienta `dotnet-ef`).
5. **Frontend** (genera la interfaz dentro de `backend/wwwroot`):
   ```
   cd frontend
   npm install
   npm run build
   cd ..
   ```
6. **Ejecutar:**
   ```
   cd backend
   dotnet run
   ```
   Abrir https://localhost:49180 e iniciar sesión con el usuario del paso 3.
   (Para desarrollar el frontend con recarga en vivo: `npm run dev` en `frontend` y abrir http://localhost:5173; Vite reenvía `/api` al backend.)
7. **Pruebas automáticas** (desde la raíz del repositorio):
   ```
   dotnet test
   ```
   Hay también una lista de pruebas manuales en [`docs/pruebas-manuales.md`](docs/pruebas-manuales.md).

> En producción las migraciones **no** se aplican solas (por seguridad): se ejecutan como paso de despliegue.

## 2. Reglas de negocio y por qué

Todas se aplican **en el servidor** (`ValidadorPeru`, `ContactosApiController`, `FotoService`); la pantalla solo avisa antes para ayudar.

| Regla | Por qué |
|-------|---------|
| Nombres y apellidos obligatorios, 2–80 caracteres, solo letras, espacios, apóstrofe, punto y guion | Evita basura, scripts y datos vacíos; permite nombres reales como "O'Brien" o "De la Cruz-Ruiz" |
| **DNI de exactamente 8 dígitos (0–9)** | Formato del DNI peruano. Se valida con `[0-9]` y no `\d` porque en .NET `\d` acepta dígitos de otros alfabetos |
| **DNI único por usuario**, garantizado además por un índice único en la base de datos (`OwnerId + Dni`) | Evita los contactos duplicados del problema original. Es por usuario (y no global) porque cada usuario solo ve sus contactos: un DNI global le revelaría que otra persona ya tiene a ese contacto |
| Teléfono peruano: móvil de 9 dígitos que empieza con 9; fijo de Lima `01` + 7 dígitos; fijo de provincia `0` + código 41–84 + 6 dígitos. Acepta espacios, guiones, paréntesis y prefijo `+51`/`0051` | Así son los números del Perú; `812345678` se rechaza. Se guarda normalizado (`987654321`) para poder buscar y detectar repetidos |
| Máximo 5 teléfonos y 5 correos; sin repetidos dentro del mismo contacto | Evita abusos y datos duplicados |
| **Un contacto necesita al menos un teléfono o un correo** | Un contacto que no se puede contactar no sirve |
| Correo con formato válido (se guarda en minúsculas, máx. 254 caracteres) | Evita errores de tipeo y comparaciones distintas por mayúsculas |
| **Foto obligatoria al crear**; al editar se puede conservar la actual. Solo JPG o PNG, máximo 2 MB, tipo verificado por el contenido (firma del archivo) | El caso pide una foto por contacto. Un `.txt` renombrado a `.jpg` no debe pasar; el límite evita llenar el disco |
| Cada usuario solo ve y modifica sus contactos | "Cualquiera puede ver todo" era uno de los problemas del caso |

## 3. Decisiones principales

- **Stack:** ASP.NET Core 8 + EF Core + SQL Server (el que conozco y el que ya tengo instalado), con React compilado. Es **un solo proyecto desplegable**: `npm run build` deja la interfaz en `backend/wwwroot` y el mismo servidor sirve pantallas y API (monolito).
  Elegí API REST + React en vez de Razor/MVC por la experiencia de uso en pantalla (formularios dinámicos, errores por campo sin recargar).
- **Modelo de datos:** `Contacto` (propietario `OwnerId` → `AspNetUsers`) 1—N `Telefono` y 1—N `Correo`, con borrado en cascada. Índices únicos: `(OwnerId, Dni)`, `(ContactoId, Numero)`, `(ContactoId, Direccion)`.
  La foto se guarda como **archivo** (`App_Data/fotos/<guid>.jpg|png`) y en la base solo su nombre: la base no engorda y los archivos no quedan expuestos por URL.
- **Sesión persistente:** cookie de autenticación `hnc.auth` (HttpOnly, Secure, SameSite=Strict) creada con `isPersistent: true`, **30 días con expiración deslizante**: se renueva cada vez que la persona usa el sistema, así que sobrevive a recargar, cerrar el navegador y volver al día siguiente, hasta que pulse "Cerrar sesión".
  Al abrir la app, React llama a `/api/auth/me` para saber si la cookie sigue válida. Las **llaves de protección de datos** que cifran la cookie se guardan en `App_Data/keys` (cifradas con DPAPI en Windows), para que un reinicio del servidor no cierre todas las sesiones.
- **Seguridad:**
  - Contraseñas con hash (ASP.NET Core Identity, PBKDF2), mínimo 10 caracteres con mayúscula, minúscula, número y símbolo; bloqueo de 15 minutos tras 5 intentos fallidos; mensaje genérico y pequeña espera si el correo no existe (no revela qué correos están registrados).
  - **Todo requiere sesión por defecto** (`FallbackPolicy`): sin sesión, la API responde 401. Solo el login, el token CSRF y la página de la app son públicos.
  - **Anti-CSRF:** token en el header `X-XSRF-TOKEN` validado en todo POST/PUT/DELETE; cookie SameSite=Strict.
  - **Aislamiento entre usuarios:** toda consulta pasa por `Mios()`; pedir el contacto de otro usuario da 404.
  - **Fotos:** fuera de `wwwroot`, nombre generado por el servidor (GUID), tipo verificado por contenido, tamaño limitado (también a nivel de petición) y servidas solo a su dueño autenticado. Los nombres se validan con una expresión estricta (sin `../`).
  - **Entrada/salida:** DTOs de entrada (nunca se enlaza la entidad), consultas parametrizadas por EF Core (sin SQL concatenado), React escapa el contenido (sin XSS) y la API no expone `OwnerId` ni rutas internas.
  - **Cabeceras:** `Content-Security-Policy`, `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, HTTPS forzado y HSTS fuera de desarrollo.
  - **Claves y datos personales fuera del repositorio:** user-secrets / variables de entorno; `.gitignore` excluye `secrets.json`, `.env`, `App_Data/` (fotos y llaves), `bin/`, `obj/` y `node_modules/`. En el repositorio solo hay `backend/secrets.example.json`.

## 4. Cómo trabajé con la IA

**Agente:** Claude. **Para qué:** proponer la arquitectura, generar código, explicar errores y redactar documentación. Antes de hacer commit leí cada archivo y lo probé.
El detalle completo está en [`docs/ia-log.md`](docs/ia-log.md) y las instrucciones que le di al agente, en [`CLAUDE.md`](CLAUDE.md). Resumen de lo que corregí o descarté:

- La IA propuso Razor/MVC; lo cambié a **API REST + React** servido desde `wwwroot`.
- El filtro anti-CSRF falló con `AddControllers()`; lo cambié a `AddControllersWithViews()`.
- `dotnet ef` quedó bloqueado por una directiva de control de aplicaciones de Windows (`0x800711C7`); reutilicé la migración ya generada y comprobé que aplica.
- La IA propuso DNI único global; lo cambié a **único por usuario**.
- En la revisión final se encontró que la validación del DNI aceptaba un salto de línea final y dígitos de otros alfabetos (`\d` y `$` en .NET); lo corregí a `[0-9]` y `\z` y agregué pruebas que lo cubren.

**Cómo verifiqué lo que generó:** (1) pruebas unitarias xUnit de `ValidadorPeru` y `FotoService` (`dotnet test`); (2) pruebas manuales de cada regla, de la sesión y de la seguridad, anotadas en [`docs/pruebas-manuales.md`](docs/pruebas-manuales.md); (3) lectura del código y de la migración generada.

## 5. Lo que agregué por mi cuenta

- **Pruebas unitarias** de las reglas de negocio y de las fotos (incluye `.txt` renombrado a `.jpg`, foto de más de 2 MB y nombres con `../`).
- **Aislamiento entre usuarios** (cada uno ve solo sus contactos) y DNI único por usuario: responde al problema "cualquiera puede ver todo".
- **Bloqueo de cuenta** por intentos fallidos y política de contraseñas fuerte.
- **Llaves de sesión persistentes** en disco para que reiniciar el servidor no cierre las sesiones.
- **Búsqueda por palabras** (nombre + apellido, DNI, teléfono o correo).
- **Lista de pruebas manuales** y esta documentación de decisiones.
- **Lo que dejé fuera a propósito:** registro público de usuarios (solo se entra con usuarios creados por TI, porque el caso pide que "solo los usuarios registrados" entren y no un autoservicio abierto), roles y recuperación de contraseña por correo.

## 6. Qué mejoraría con más tiempo

- Reprocesar las fotos (redimensionar y reescribir) para eliminar metadatos y contenido oculto, y validar que realmente decodifican como imagen.
- Pantalla para administrar usuarios, roles y recuperación de contraseña.
- Control de concurrencia al editar (que dos personas no se pisen) y auditoría de cambios.
- Paginación en la lista (hoy devuelve hasta 200 contactos) y exportar/importar desde Excel.
- Limitar peticiones por IP (*rate limiting*) y registrar eventos de seguridad.
- Pruebas de integración de la API y pruebas de interfaz; integración continua en GitHub Actions.
- Validación de correo más estricta (hoy se apoya en `MailAddress`).
