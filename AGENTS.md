# Desarrollo de CRUCE

Lee README.md y docs/estado-del-proyecto.md antes de continuar.
Mantén el stack Angular, ASP.NET Core, PostgreSQL, Auth0, R2 y Postmark.
Consulta docs/arquitectura.md para el acceso y las decisiones pendientes.

Usa pnpm 11.25.0 y conserva pnpm-lock.yaml. Angular genera
src/Cruce.Server/wwwroot localmente. Verifica entregas con scripts/Setup.ps1
y las pruebas funcionales correspondientes al cambio.

Guarda secretos de desarrollo en .NET User Secrets. Evita credenciales en
código, documentación, logs y commits. Confirma las reglas de negocio
pendientes antes de incorporarlas como requisitos.
