# Guía de Git para la entrega

> Estos commits reconstruyen el trabajo que ya estaba hecho en local. Desde aquí, haz **un commit por cambio real**
> (cada corrección, prueba o arreglo del README). No uses `commit --amend` ni `push --force` sobre lo ya subido.
> Nota: los commits intermedios agrupados por capa pueden no compilar por separado; el último sí debe compilar.

## 0. Antes del primer commit
```
git init
git config user.name "Tu Nombre"
git config user.email "tu-correo@ejemplo.com"
git status
```
Revisa que `git status` **no** muestre `bin/`, `obj/`, `.vs/`, `node_modules/`, `App_Data/` ni `secrets.json`.

## 1. Commits (ejecuta de a uno, en este orden)
```
git add .gitignore
git commit -m "chore: agrega .gitignore (bin, obj, node_modules, secretos y fotos)"

git add CLAUDE.md
git commit -m "docs: agrega CLAUDE.md con reglas y contexto para el agente de IA"

git add backend/ContactosHNC.csproj backend/appsettings.json backend/Properties
git commit -m "chore: proyecto base ASP.NET Core 8 con SQL Server"

git add backend/Models/Contacto.cs backend/Data/AppDbContext.cs backend/Migrations
git commit -m "feat: modelo de datos (contacto, teléfonos, correos), DNI único por usuario y migración inicial"

git add backend/Services/ValidadorPeru.cs
git commit -m "feat: reglas peruanas de DNI, teléfono y correo"

git add backend/Services/FotoService.cs
git commit -m "feat: servicio de fotos (JPG/PNG, 2 MB, validación por contenido, fuera de wwwroot)"

git add backend/Models/Dtos.cs backend/Data/DbSeeder.cs backend/Controllers/AuthController.cs
git commit -m "feat: login persistente con Identity, bloqueo por intentos y token anti-CSRF"

git add backend/Controllers/ContactosApiController.cs
git commit -m "feat: API de contactos (crear, ver, buscar, editar, eliminar) aislada por usuario"

git add backend/Program.cs
git commit -m "feat: configuración de seguridad (cookie, deny-by-default, CSRF, cabeceras, llaves de sesión)"

git add frontend
git commit -m "feat: interfaz React (login, lista con búsqueda, detalle, formulario)"

git add backend/secrets.example.json
git commit -m "chore: agrega secrets.example.json con valores de ejemplo"

git add HncContactos.sln tests
git commit -m "test: pruebas unitarias de ValidadorPeru y FotoService"

git add docs/pruebas-manuales.md
git commit -m "docs: lista de pruebas manuales de validaciones, sesión y seguridad"

git add docs/ia-log.md
git commit -m "docs: registro de trabajo con IA"

git add README.md docs/guia-git.md
git commit -m "docs: README con instalación, reglas de negocio, decisiones y uso de IA"
```

## 2. Revisar antes de subir
```
git status
git ls-files
```
`git status` debe quedar limpio. En `git ls-files` **no** debe aparecer: `bin/`, `obj/`, `node_modules/`, `.vs/`,
`App_Data/`, `secrets.json`, ninguna foto, ninguna clave.

## 3. Subir a GitHub (repositorio público, vacío, sin README)
```
git branch -M main
git remote add origin https://github.com/TU_USUARIO/TU_REPO.git
git push -u origin main
```

## 4. ZIP de entrega
Crea el ZIP **desde el repositorio**, para no arrastrar nada que Git ignora:
```
git archive --format=zip --output=../hnc-contactos.zip HEAD
```
(Incluye solo lo que está en Git: sin `bin`, `obj`, `node_modules`, `.env`, secretos ni fotos.)
