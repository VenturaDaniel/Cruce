# CRUCE

Plataforma para conectar profesionales de relaciones públicas y periodistas.
Actualmente están implementados el acceso con Auth0, la sesión persistente y el cierre.

## Preparar otro equipo

Instala Git, PowerShell 7, un SDK estable de .NET 10 y Node.js 24.15 o posterior
de la rama 24. Instala pnpm con npm install --global pnpm@11.25.0.
Puedes trabajar con VS Code, Visual Studio o Rider.

```powershell
git clone https://github.com/VenturaDaniel/Cruce.git
cd Cruce
pwsh -File ./scripts/Setup.ps1 -TrustCertificate
pwsh -File ./scripts/Start.ps1
```

Abre [CRUCE local](https://localhost:7240/). Mantén la terminal abierta.
Usa Ctrl+C para detenerlo. Start compila Angular y arranca ASP.NET Core.
Puedes usar Start.ps1 -SkipBuild si Angular ya está compilado.
Los scripts resuelven las rutas desde su ubicación.

## Configurar Auth0

Usa la aplicación **Regular Web Application** del tenant de desarrollo.
En su pestaña **URLs** deben figurar estas direcciones.

| Campo | Valor |
|---|---|
| Allowed Callback URLs | https://localhost:7240/callback |
| Allowed Logout URLs | https://localhost:7240/ |

```powershell
pwsh -File ./scripts/Configure-Auth0.ps1 -Domain dev-psb3jg4bfdfxfpjl.us.auth0.com -ClientId JA65q9iyq8kHEu9fmJuqSnpKiufpipm7
```

El script solicita el Client Secret mediante entrada oculta y lo guarda en .NET
User Secrets, fuera del repositorio. Obtén el secreto en Auth0 y configúralo en cada
equipo. Reinicia el servidor para aplicarlo. User Secrets es un almacén de desarrollo.
El despliegue usará el mecanismo de secretos del alojamiento elegido.

Durante el desarrollo la pantalla puede abrir antes de configurar Auth0 y muestra
un aviso. El acceso real requiere las tres claves. Auth0 genera los correos de
verificación y recuperación. Su envío mediante Postmark queda por configurar.

## Trabajar y verificar

En otra terminal, pnpm --dir src/Cruce.Web watch recompila Angular mientras editas.
Recarga el navegador tras la compilación. Reinicia el backend cuando cambies C#.

Setup.ps1 restaura desde el lockfile y compila ambos proyectos. Para la prueba
funcional, inicia sesión desde CRUCE, completa Auth0, recarga y cierra sesión.
El usuario confirmó los tres recorridos en desarrollo. El repositorio todavía
no incorpora una suite de pruebas automatizadas.

## Sincronizar avances

Antes de trabajar en otro equipo, ejecuta git pull --ff-only. Al terminar:

```powershell
git status
git add .
git commit -m "Describe el avance"
git push
```

Git incluye el código y la documentación de la raíz. Las dependencias y compilaciones
se regeneran localmente y las credenciales se configuran en cada equipo.

## Continuar el desarrollo

- [Estado y próximos pasos](docs/estado-del-proyecto.md).
- [Arquitectura y configuración](docs/arquitectura.md).
- [Problemas frecuentes](docs/desarrollo-local.md).
