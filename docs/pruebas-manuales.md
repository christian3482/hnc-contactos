# Pruebas manuales

Completa la columna **Resultado** después de ejecutar cada prueba tú mismo (OK / falla + qué pasó). No marques OK sin haberla hecho.

## Validaciones en el servidor
| # | Prueba | Esperado | Resultado |
|---|--------|----------|-----------|
| 1 | Crear contacto con DNI de 7 dígitos | Rechaza: "El DNI debe tener exactamente 8 dígitos." | |
| 2 | Crear dos contactos con el mismo DNI (mismo usuario) | El segundo se rechaza: "Ya existe un contacto con este DNI." | |
| 3 | Teléfono `812345678` | Rechaza el teléfono | |
| 4 | Teléfono `987 654 321` y `+51 987654321` | Se aceptan y se guardan como `987654321` (sin repetirse) | |
| 5 | Contacto sin ningún teléfono ni correo | Rechaza: "debe tener al menos un teléfono o un correo" | |
| 6 | Correo `sin-arroba.com` | Rechaza el correo | |
| 7 | Foto de más de 2 MB | Rechaza: "La foto supera los 2 MB." | |
| 8 | Archivo `.txt` renombrado a `.jpg` | Rechaza: "Solo se aceptan imágenes JPG o PNG." | |
| 9 | Editar un contacto y ponerle el DNI de **otro** contacto tuyo | Rechaza: "Ya existe un contacto con este DNI." | |

## Sesión y seguridad
| # | Prueba | Esperado | Resultado |
|---|--------|----------|-----------|
| 10 | Abrir `https://localhost:49180/api/contactos` sin sesión | 401 | |
| 11 | Abrir `/api/contactos/1/foto` sin sesión | 401 | |
| 12 | Recargar la página con sesión iniciada | Sigue dentro | |
| 13 | Cerrar el navegador y volver a abrirlo | Sigue dentro | |
| 14 | Reiniciar el servidor (detener y volver a ejecutar) y recargar | Sigue dentro (llaves en `App_Data/keys`) | |
| 15 | Volver al día siguiente | Sigue dentro | |
| 16 | Cerrar sesión y recargar | Pide iniciar sesión | |
| 17 | 5 contraseñas incorrectas seguidas | Cuenta bloqueada 15 min (mensaje 429) | |
| 18 | Crear un segundo usuario y pedir `/api/contactos/{id}` de un contacto del primero | 404 (no ve contactos ajenos) | |
| 19 | POST sin el header `X-XSRF-TOKEN` | 400 (anti-CSRF) | |
| 20 | Pedir `https://localhost:49180/App_Data/fotos/<archivo>.jpg` | No se sirve (404 o la SPA, nunca la foto) | |

## Funcionalidad
| # | Prueba | Esperado | Resultado |
|---|--------|----------|-----------|
| 21 | Crear, ver, editar y eliminar un contacto | Funciona; al eliminar desaparece también su foto de `App_Data/fotos` | |
| 22 | Buscar por nombre, DNI, teléfono, correo, y por nombre + apellido ("juan perez") | Encuentra el contacto | |
| 23 | `npm run build` y entrar a https://localhost:49180 | Se ve la misma app servida por ASP.NET (monolito) | |
