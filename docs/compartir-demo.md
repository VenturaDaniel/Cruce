# Compartir CRUCE con otros usuarios

La demostración utiliza Cloudflare Quick Tunnel: genera un enlace HTTPS público
hacia el servidor de este equipo, con Angular, API y la misma base PostgreSQL.
Los participantes no necesitan instalar el proyecto. Auth0 continúa controlando
el acceso y CRUCE mantiene permisos, privacidad y revisión previa de publicaciones.

## Iniciar

1. Enciende Docker Desktop y prepara PostgreSQL con `scripts/Database.ps1` si está detenido.
2. Detén la terminal de CRUCE con Ctrl+C si ocupa el puerto 7240.
3. Ejecuta `pwsh -File ./scripts/Share.ps1`. Con una compilación actualizada puedes
   utilizar `-SkipBuild`.
4. Copia el enlace impreso. El registro local `.tools/tunnel/current.json` también
   contiene las direcciones de esta ejecución y sus procesos; no se guarda en Git.
5. En Auth0, abre **Applications → Applications → aplicación Regular Web de CRUCE →
   URLs**. Comprueba el Client ID indicado en README.
6. En **Allowed Callback URLs**, agrega `https://HOST_GENERADO.trycloudflare.com/callback`.
   Conserva `https://localhost:7240/callback`.
7. En **Allowed Logout URLs**, agrega `https://HOST_GENERADO.trycloudflare.com/`.
   Conserva `https://localhost:7240/`. Guarda los cambios y prueba el enlace en otro
   navegador. No habilites comodines ni cambies el tipo de aplicación.

Los campos separados por comas admiten varias URLs. El script imprime los valores
exactos; sustituye HOST_GENERADO por el nombre de esa ejecución. No hace falta
exponer PostgreSQL, configurar CORS de Angular ni entregar el Client Secret.
La portada es pública; las operaciones de la API siguen requiriendo sesión.

## Comprobación con dos personas

- Abre el enlace desde otro equipo o un teléfono con datos móviles.
- Inicia sesión, abre el perfil y comprueba las publicaciones visibles para ese rol.
- Repite con otra cuenta en otro navegador; las sesiones deben ser independientes.
- Cierra sesión y comprueba que el navegador vuelva al enlace público.
- Comprueba que el acceso local siga funcionando en https://localhost:7240/.

Validación realizada el 6 de diciembre de 2026: portada y comprobación de servicio
accesibles por HTTPS público, API protegida sin sesión, entrada real del administrador
mediante Auth0 con sus permisos y salida de vuelta a la portada pública. Se conservaron
las direcciones de localhost. La URL concreta depende de cada ejecución del túnel.

## Duración y límites

Mantén el equipo encendido, con conexión a Internet, PostgreSQL y la terminal del
script abiertos. Ctrl+C detiene únicamente el servidor y el conector iniciados por
ese script. No elimina datos ni detiene la base. El enlace cambia al volver a crear
el túnel: agrega la nueva URL a Auth0 y retira las URLs anteriores cuando termines.
Los datos escritos por los participantes quedan en la base local habitual.

Este acceso sirve para pruebas y presentaciones. No es un despliegue permanente;
para una dirección estable hay que definir alojamiento o un túnel con dominio
propio. Quick Tunnels no garantiza disponibilidad, admite hasta 200 peticiones
simultáneas en curso y no admite Server-Sent Events. Fuente:
[documentación de Cloudflare](https://developers.cloudflare.com/tunnel/get-started/quick-tunnels/).

## Configuración técnica

El conector se descarga del repositorio oficial de Cloudflare verificando SHA256,
en `.tools/tunnel`, fuera de Git. El origen HTTP escucha solo en 127.0.0.1:7241;
la conexión pública es HTTPS. El servidor conserva además https://localhost:7240.
`LocalProxy:Enabled` permite interpretar X-Forwarded-Proto exclusivamente desde
127.0.0.1 o ::1, con un salto máximo. No se acepta X-Forwarded-Host y AllowedHosts
se limita a localhost y al nombre concreto del túnel. Los errores se manejan sin
exponer trazas de desarrollo y no se registran las consultas de callback.
Sin esta opción el inicio local conserva su configuración habitual. Otros proxies
o un despliegue definitivo requieren configurar explícitamente su topología.

Si falla la conexión, revisa los registros `.tools/tunnel/tunnel-*.log`, que no
forman parte del repositorio. Si el puerto está ocupado, vuelve a la terminal que
ejecutó CRUCE y detén ese proceso antes de volver a compartir.
