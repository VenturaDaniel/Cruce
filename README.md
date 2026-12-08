# CRUCE

Plataforma para conectar profesionales PR y periodistas. Incluye acceso con Auth0,
perfiles profesionales, permisos, oportunidades, solicitudes, propuestas privadas y
un panel de revisión. Las publicaciones requieren aprobación antes de ser visibles.
Esta entrega no implementa envío ni recepción de correos.

## Preparar otro equipo

Requisitos: Git, PowerShell 7, SDK .NET 10 estable, Node.js 24.15 o posterior de la
rama 24, pnpm 11.25.0 y Docker Desktop para PostgreSQL local.

```powershell
git clone https://github.com/VenturaDaniel/Cruce.git
cd Cruce
pwsh -File ./scripts/Setup.ps1 -TrustCertificate
pwsh -File ./scripts/Database.ps1
pwsh -File ./scripts/Migrate.ps1
pwsh -File ./scripts/Configure-Auth0.ps1 -Domain dev-psb3jg4bfdfxfpjl.us.auth0.com -ClientId JA65q9iyq8kHEu9fmJuqSnpKiufpipm7
pwsh -File ./scripts/Start.ps1
```

Abre [CRUCE local](https://localhost:7240/). Mantén abierta la terminal; Ctrl+C detiene
el servidor. Start compila Angular; `-SkipBuild` permite reutilizar la compilación.
Las rutas de los scripts no dependen de la carpeta desde la que se ejecutan.

## Compartir una demostración por enlace

Con PostgreSQL encendido, detén la terminal del servidor local y ejecuta:

```powershell
pwsh -File ./scripts/Share.ps1
```

Genera una URL HTTPS temporal de Cloudflare Tunnel y arranca CRUCE. Si ya compilaste,
puedes usar `-SkipBuild`. Agrega las direcciones que imprime en **Allowed Callback
URLs** y **Allowed Logout URLs** de la aplicación Auth0, conservando localhost.
Cada persona entra con su propia cuenta y sus permisos habituales. Consulta
[cómo compartir y comprobar el acceso](docs/compartir-demo.md).

Database crea únicamente el contenedor `cruce-postgres`, con PostgreSQL 18, puerto
local 15432 y volumen `cruce-postgres-data`. Genera una contraseña y guarda la
conexión fuera del repositorio. No modifica otras instalaciones de PostgreSQL.
También puedes configurar una instancia propia mediante `ConnectionStrings:Cruce`.
Migrate aplica scripts SQL versionados explícitamente; arrancar la web no migra datos.

## Auth0 y administrador inicial

Usa una **Regular Web Application** con estas URLs:

| Campo de Auth0 | Valor |
|---|---|
| Allowed Callback URLs | https://localhost:7240/callback |
| Allowed Logout URLs | https://localhost:7240/ |

Configure-Auth0 solicita el secreto con entrada oculta. No lo guardes en Angular ni
en Git. Reinicia el servidor después de configurar secretos. La autenticación ya
existente se conserva; el perfil de CRUCE se crea al entrar al panel.

El primer usuario no recibe administración automáticamente. Para designar una
cuenta, copia su identidad desde **Mi perfil → Identidad de mi cuenta**:

```powershell
pwsh -File ./scripts/Configure-Admin.ps1 -Subject 'auth0|IDENTIFICADOR_REAL' -Issuer 'https://dev-psb3jg4bfdfxfpjl.us.auth0.com/'
```

Reinicia y entra con esa cuenta. Podrás revisar perfiles/publicaciones, administrar
categorías y asignar roles. `Bootstrap` concede el rol a esa identidad cada vez que
entra: retira ambas claves Bootstrap del almacén cuando ya no necesites el arranque
inicial. El rol concedido permanece en PostgreSQL. La web bloquea cambiar el acceso
propio y quitar al último administrador activo.

## Trabajar y verificar

```powershell
pwsh -File ./scripts/Setup.ps1
pwsh -File ./scripts/Test.ps1
```

Setup instala desde el lockfile y compila Angular y ASP.NET Core. Test usa PostgreSQL
real, crea una base temporal `cruce_test_*` y la elimina al finalizar. La cuenta de
pruebas de PostgreSQL requiere permisos de crear bases; usa una instancia local.
No usa ni modifica los usuarios/publicaciones de la base `cruce`.

Las pruebas cubren moderación previa, búsqueda, privacidad, autoría, permisos,
revocación, suspensión, CSRF y propuestas simultáneas duplicadas. La autenticación
sustituta existe exclusivamente dentro del proyecto de pruebas. El inicio de sesión
real, la recarga y la salida con Auth0 fueron confirmados anteriormente por el usuario.

Para editar Angular: `pnpm --dir src/Cruce.Web watch`; después recarga el navegador.
Reinicia el backend cuando cambies C#.

## Archivos y correos

La integración privada con R2 está preparada y permanece oculta sin credenciales.
Consulta [arquitectura](docs/arquitectura.md) para sus claves y validaciones pendientes.
No se ha comprobado una transferencia real a R2. No se implementa Postmark en esta
entrega. Los correos propios de Auth0 dependen de la configuración de su tenant.

## Sincronizar y continuar

Ejecuta `git pull --ff-only` antes de trabajar en otro equipo. Al terminar:

```powershell
git status
git add .
git commit -m "Describe el avance"
git push
```

Git guarda código, migraciones y documentación. Los secretos, dependencias,
compilaciones, archivos R2 y datos PostgreSQL no viajan con Git. Para conservar los
datos entre equipos usa una base compartida o un respaldo/restauración explícitos.
No elimines el volumen Docker para actualizar el código.

- [Estado, reglas y pendientes](docs/estado-del-proyecto.md).
- [Arquitectura, datos y configuración](docs/arquitectura.md).
- [Permisos y recorrido de prueba](docs/funcionalidad-mvp.md).
- [Problemas frecuentes](docs/desarrollo-local.md).
- [Cuentas y datos de demostración](docs/demostracion.md).
- [Guion y preparación de la presentación](docs/guion-demo.md).
- Guía funcional para clientes: [Word editable](docs/cliente/CRUCE-guia-funcional.docx)
  y [PDF para compartir](output/pdf/CRUCE-guia-funcional.pdf). Explica roles, datos,
  recorridos de uso, privacidad y límites de la versión actual.
