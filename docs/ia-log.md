# Registro de trabajo con IA

**Agente usado:** Claude
**Para qué:** proponer la arquitectura, generar y revisar código, explicar errores y redactar documentación.

Regla que seguí: no hice commit de nada que no pudiera explicar.

## Qué propuso la IA y qué corregí o descarté

| # | La IA propuso | Qué hice | Por qué |
|---|---------------|----------|---------|
| 1 | ASP.NET Core Razor/MVC con vistas en el servidor | Lo cambié a **API REST + React** compilado y servido desde `wwwroot` | Separar la interfaz (React) de la lógica y los datos (API en ASP.NET Core). Sigue siendo un solo proyecto desplegable porque el build de React queda dentro de `backend/wwwroot`. |
| 2 | `AddControllers()` con el filtro anti-CSRF | Falló en ejecución; lo cambié a `AddControllersWithViews()` | `AddControllers()` no registra los servicios de vistas, entre ellos el de antiforgery (`IAntiforgery`), que necesita el filtro global `AutoValidateAntiforgeryTokenAttribute`; sin ellos la aplicación falla al procesar peticiones. `AddControllersWithViews()` sí los registra. Además dejé configurado `AddAntiforgery` con el header `X-XSRF-TOKEN` para que React envíe el token. |
| 3 | `dotnet ef migrations add` para crear la migración | Falló por una directiva de control de aplicaciones de Windows (`0x800711C7`); **reutilicé la migración ya generada** (`Migrations/20261210180022_Inicial`) y la apliqué al arrancar con `Database.Migrate()` | La herramienta estaba bloqueada por el sistema, no por el código. Comprobé que la migración coincide con el modelo: contiene el índice único `(OwnerId, Dni)`, `Dni` como `char(8)` y los largos máximos definidos en `AppDbContext`. Confirmé que las tablas existen porque la aplicación arrancó con `Database.Migrate()` sin errores y pude crear, listar, editar y ver contactos con su foto (las pantallas funcionan, así que las tablas `Contactos`, `Telefonos` y `Correos` están creadas y reciben datos). |
| 4 | DNI único **global** | Lo cambié a único **por usuario** | Cada usuario ve solo sus contactos; un DNI único global le revelaría que otra persona ya tiene a ese contacto. |

## Hallazgos de la revisión final (hecha con IA, antes de subir)

| # | Hallazgo | Corrección |
|---|----------|------------|
| 6 | `ValidadorPeru` usaba `\d` y `$`: en .NET aceptan dígitos de otros alfabetos y un salto de línea final (`"75906239\n"` pasaba como DNI) | Cambiado a `[0-9]` y `\z`; agregadas pruebas para esos casos |
| 7 | El ZIP del proyecto incluía `secrets.json` (con una clave), fotos reales de `App_Data`, `bin/`, `obj/`, `.vs/` y `node_modules/` | Se excluyeron; el repositorio solo lleva `backend/secrets.example.json`; el `.gitignore` los bloquea |
| 8 | Las llaves que cifran la cookie de sesión no se guardaban de forma explícita: si se pierden, las sesiones se cierran al reiniciar | Se guardan en `App_Data/keys` (cifradas con DPAPI en Windows) |
| 9 | `tests-ejemplo/` era una plantilla con métodos que no existen; `dotnet test` no tenía nada que ejecutar | Proyecto real `tests/ContactosHNC.Tests` con pruebas de `ValidadorPeru` y `FotoService` |
| 10 | La búsqueda no encontraba "nombre apellido" juntos | Búsqueda por palabras |
| 11 | El README mencionaba archivos que no existían y no explicaba la política de contraseñas | README y `CLAUDE.md` corregidos |

## Cómo verifiqué lo que generó la IA

- **Pruebas unitarias** (`dotnet test`): escribí 51 casos (42 de `ValidadorPeru` y 9 de `FotoService`). Resultado de mi última ejecución: 
Resumen de pruebas: total: 51; con errores: 0; correcto: 51; omitido: 0; duración: 4.9 s

Historial de verificación:
1. Primer intento: 50 correctas y 1 fallida (Jpg_real_se_guarda_con_nombre_generado_por_el_servidor,
   IOException al borrar el archivo). Causa: la prueba generada por la IA abría la foto con
   Abrir() y nunca cerraba el stream.
2. Corrección 1: cerré el stream en la prueba antes de llamar a Eliminar().
3. Corrección 2: endurecí FotoService (FileShare.Delete en Abrir y try/catch en Eliminar),
   porque en la app real un borrado con la foto en uso habría dado un error 500 tras guardar
   en la base de datos.
4. Segundo intento: Windows bloqueó la DLL (0x800711C7, directiva de control de aplicaciones)
   y fallaron las 51 sin ejecutarse. Lo resolví con `dotnet clean` y repitiendo `dotnet test`.
5. Resultado final: 51 de 51 correctas.

- **Pruebas manuales:** lista en [`pruebas-manuales.md`](pruebas-manuales.md) con su resultado.
- **Seguridad:** `GET /api/contactos` sin sesión devuelve 401; las fotos no se sirven por URL directa; un usuario no ve contactos de otro.
- **Sesión:** recargar, cerrar y reabrir el navegador, reiniciar el servidor, volver otro día y cerrar sesión.
- **Lectura del código:** revisé línea por línea `Program.cs`, `ValidadorPeru.cs`, `FotoService.cs`, `AuthController.cs`, `ContactosApiController.cs`, `AppDbContext.cs`, la migración `20261210180022_Inicial.cs`, y en el frontend `api.js`, `auth.jsx` y `Formulario.jsx`.

## Cosas que no entendí al inicio y aprendí

- La diferencia entre una aplicación ASP.NET Core con vistas Razor y una arquitectura con API REST y React.
- La importancia de configurar correctamente los servicios MVC para usar el filtro anti-CSRF.
- La diferencia entre validar la unicidad de un DNI globalmente y hacerlo por usuario para proteger la privacidad de los contactos.
- Que en .NET `\d` acepta dígitos de otros alfabetos y `$` acepta un salto de línea final, por eso para validar un DNI se usa `[0-9]` y `\z`.
- Que si las llaves de protección de datos no se guardan en disco, un reinicio del servidor puede invalidar todas las sesiones, aunque la cookie siga siendo "persistente".
