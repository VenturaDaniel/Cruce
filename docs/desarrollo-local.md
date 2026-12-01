# Problemas frecuentes

## La web no abre

Comprueba que scripts/Start.ps1 sigue ejecutándose y muestra
Now listening on: https://localhost:7240. Al cerrar la terminal o apagar el equipo,
vuelve a arrancar el servidor. Si el puerto está ocupado, revisa qué proceso lo usa.
La interfaz en wwwroot se genera mediante Setup o Start.

## Certificado sin confianza

Ejecuta dotnet dev-certs https --trust y sigue la confirmación del sistema.

## La pantalla solicita configurar Auth0

Ejecuta scripts/Configure-Auth0.ps1 con el usuario que inicia el servidor.
Revisa que las variables Auth0__Domain, Auth0__ClientId y Auth0__ClientSecret
no tengan valores antiguos, porque tienen prioridad sobre User Secrets.
Reinicia el servidor.

## Callback URL mismatch

En la pestaña URLs de la aplicación registra https://localhost:7240/callback.
Para salir, registra https://localhost:7240/ en Allowed Logout URLs.

## invalid_request por sesión perdida

Entra en https://localhost:7240/ y pulsa Iniciar sesión. Una URL antigua del
formulario de Auth0 puede referirse a una transacción caducada.

## Contraseña débil

El registro debe cumplir la política de la conexión de Auth0. Usa una contraseña
única generada por un gestor y revisa los requisitos del formulario.

## Instalación o compilación

Comprueba .NET 10, Node.js 24.15 o posterior de la rama 24 y pnpm 11.25.0.
Setup comprueba las versiones y se detiene si falla un comando. La instalación
usa pnpm-lock.yaml. Conserva ese archivo en Git al actualizar dependencias.
