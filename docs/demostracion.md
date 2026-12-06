# Demostración de CRUCE

Estos datos son ficticios y están cargados en la base local de desarrollo. Las seis
cuentas existen en el tenant Auth0 de desarrollo; cada una tiene una contraseña
aleatoria distinta. Los dominios .test identifican cuentas de ejemplo y no reciben
correo; no se deben usar como cuentas personales ni para recuperación por email.

| Cuenta | Perfil y nombre | Organización / tema |
|---|---|---|
| pr1@demo.cruce.test | PR · Lucía Torres | Nexo Tecnología · TI |
| pr2@demo.cruce.test | PR · Mateo Salazar | Círculo Cultural · Cultura |
| pr3@demo.cruce.test | PR · Valeria Ríos | Horizonte Sostenible · Sostenibilidad |
| periodista1@demo.cruce.test | Periodista · Camila Vega | Radar Digital · TI |
| periodista2@demo.cruce.test | Periodista · Diego Paredes | Cuaderno Cultural · Cultura |
| periodista3@demo.cruce.test | Periodista · Sofía Mendoza | Pulso Ambiental · Sostenibilidad |

Cada PR tiene una oportunidad y cada periodista una solicitud, identificadas con
[Demo]. Las seis se crearon pendientes y se aprobaron desde la sesión real del
administrador. Los datos previos de otros usuarios se conservaron sin aprobarlos.

| Tema | Oportunidad PR | Solicitud periodista | Postulación |
|---|---|---|---|
| TI | IA responsable: una especialista disponible para entrevistas | Busco especialista en inteligencia artificial y empleo | pr1 → periodista1 |
| Cultura | La nueva escena cultural de Lima abre sus puertas | Busco voces sobre el acceso a la cultura en Lima | pr2 → periodista2 |
| Sostenibilidad | Agua y ciudad: datos para contar la sostenibilidad | Busco fuentes sobre el futuro del agua urbana | pr3 → periodista3 |

Las postulaciones se cargaron mediante una herramienta de desarrollo después de
aprobar las solicitudes. Respetan solicitud activa/vigente, autor PR, permiso y
unicidad por solicitud/PR. Sus bandejas siguen siendo privadas entre participantes.
Los perfiles figuran pendientes de verificación profesional; la aprobación del
contenido es una revisión independiente.

## Acceso local

Consulta las cuentas sin mostrar contraseñas:

```powershell
pwsh -File ./scripts/Show-DemoAccess.ps1
```

Para ver las contraseñas exclusivamente en tu terminal local:

```powershell
pwsh -File ./scripts/Show-DemoAccess.ps1 -Reveal
```

Las credenciales están en .NET User Secrets, en las claves DemoUsers. No están en
el repositorio ni se sincronizan por Git. No compartas la salida con contraseñas.
El administrador conserva su contraseña propia y no se incluye en este script.

## Repetir la preparación

```powershell
pwsh -File ./scripts/Create-DemoUsers.ps1
pwsh -File ./scripts/Seed-Demo.ps1
# Revisar/aprobar las seis publicaciones desde CRUCE.
pwsh -File ./scripts/Seed-Demo.ps1 -Proposals
```

Los comandos de carga se limitan a Development y al tenant de desarrollo. Reutilizan
las identidades y datos guardados; no reinician estados ni duplican contenido. No
existe un acceso alternativo: para entrar se utiliza Auth0 de forma normal.
Si existe una cuenta en Auth0 pero se perdió su identificador local, el registro
se detiene para revisarla; nunca cambia su contraseña automáticamente.

## Etiquetas de ejemplo

#TI, #Cultura, #Ciencia, #Salud, #Educación, #Sostenibilidad y #Agua se agregan con
la migración. #Innovación y #MedioAmbiente se crearon desde el panel administrativo
durante la comprobación. El catálogo de la base real puede ampliarse con Etiquetas.

## Comprobaciones

Ejecutar scripts/Setup.ps1 y scripts/Test.ps1. Las pruebas usan una base temporal,
no estas cuentas reales, e incluyen filtro exacto, etiquetas duplicadas/inactivas,
renombrado, permisos y paginación, además del flujo de publicación y propuestas.
