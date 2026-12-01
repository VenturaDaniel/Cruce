# CRUCE

Primer flujo de acceso con Angular, ASP.NET Core y Auth0. ASP.NET Core sirve la interfaz y mantiene la sesión en una cookie segura bajo el mismo origen.

## Abrir la web local

Usa .NET 10, Node.js 24.15 o posterior dentro de la rama 24 y pnpm 11.25.0. Desde PowerShell, en la raíz del workspace:

```powershell
dotnet dev-certs https --trust
pnpm --dir src/Cruce.Web install --frozen-lockfile
pnpm --dir src/Cruce.Web build
dotnet run --project src/Cruce.Server --launch-profile https
```

Abre [CRUCE en localhost](https://localhost:7240/) y mantén el servidor en ejecución. Durante el desarrollo, la web abre antes de configurar Auth0 y muestra cómo habilitar el acceso. Para recompilar Angular al cambiar archivos, ejecuta `pnpm --dir src/Cruce.Web watch` en otra terminal.

## Activar el inicio de sesión

En Auth0 se necesita una aplicación de tipo **Regular Web Application** para desarrollo.

| Campo en Auth0 | Valor local |
|---|---|
| Allowed Callback URLs | `https://localhost:7240/callback` |
| Allowed Logout URLs | `https://localhost:7240/` |

Guarda las credenciales desde PowerShell, en la raíz del workspace. Sustituye los valores de ejemplo por los de la aplicación de Auth0. El dominio va sin `https://`.

```powershell
dotnet user-secrets set "Auth0:Domain" "<dominio-del-tenant>" --project src/Cruce.Server
dotnet user-secrets set "Auth0:ClientId" "<client-id>" --project src/Cruce.Server
dotnet user-secrets set "Auth0:ClientSecret" "<client-secret>" --project src/Cruce.Server
```

Reinicia el servidor después de guardar las credenciales.

## Prueba de acceso

Inicia sesión desde CRUCE, completa la autenticación en Auth0 y comprueba que la sesión siga activa al recargar la página. Cierra la sesión y verifica que CRUCE vuelva a mostrar el botón de acceso.

Los correos de verificación y recuperación los genera Auth0. Cuando se configure Postmark como proveedor de entrega, el ajuste se realiza en **Branding → Email Provider** del tenant de Auth0.
