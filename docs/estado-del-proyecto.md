# Estado del proyecto

## Implementado en esta entrega

- Angular 22.3, ASP.NET Core/.NET 10 y PostgreSQL mediante EF Core/Npgsql.
- Auth0 conserva la autenticación; CRUCE vincula cada usuario por emisor y subject.
- Perfil PR o periodista, edición de datos y verificación profesional manual.
- Roles y permisos en PostgreSQL, comprobados por operación y autoría en la API.
- Oportunidades PR y solicitudes de periodistas con borrador, previsualización,
  revisión previa, rechazo, aprobación, cierre y vencimiento por fecha.
- Descubrimiento por texto en español, categoría/subcategoría, tipo, ubicación,
  sección, etiqueta y vigencia; listados paginados.
- Propuestas de PR a solicitudes activas y bandeja privada de emisor/destinatario.
- Reportes, revisión de perfiles, suspensión de cuentas, categorías, roles adicionales
  y registro de las decisiones administrativas.
- Migración SQL inicial versionada, datos de categorías/permisos y scripts de
  preparación, PostgreSQL local, migración, administrador y pruebas.
- Integración R2 preparada: permisos por recurso, URLs temporales y metadatos. Falta
  configurar y validar el servicio real; la carga está oculta mientras tanto.
- Tailwind CSS 4, iconos SVG locales, paleta verde/salvia, modo claro/oscuro,
  navegación móvil, lista/cuadrícula y paginación de 6, 12 o 24 publicaciones.
- Catálogo de etiquetas administrable con permisos, nombres únicos, estado activo,
  filtro exacto y relación indexada con publicaciones.
- Seis cuentas reales de demostración en el tenant de desarrollo: tres PR y tres
  periodistas; seis publicaciones aprobadas y tres postulaciones ficticias.
  Ver docs/demostracion.md para cuentas y herramientas, sin contraseñas en Git.
- Filtros administrativos por estado/etiqueta y búsqueda de usuarios por nombre,
  organización, rol y verificación. Auditoría con nombres y acciones legibles.
- Regreso desde detalles conservando filtros/página; acceso de solicitud a respuestas,
  aviso de propuesta ya enviada y confirmación al abandonar formularios sin guardar.
- Control de respuestas tardías al cambiar de pantalla, bloqueo de doble envío,
  estados vacíos y reintentos, y catálogos actualizados al publicar.
- Preparación y respaldo local de la demo, comprobación /health/ready y guion de
  presentación. El respaldo fue restaurado y verificado en una base temporal.
- Script Share.ps1 para generar un enlace HTTPS temporal con Cloudflare Tunnel,
  manteniendo Auth0 y la base local. Requiere agregar la URL de cada ejecución a
  las direcciones permitidas de Auth0; ver docs/compartir-demo.md.
- Acceso público temporal comprobado con Auth0: inicio real del administrador,
  conservación de permisos, cierre de sesión y rechazo de la API sin sesión.

## Reglas de la versión actual

**Confirmado por el cliente:** revisar las publicaciones antes de hacerlas visibles.
Aplica tanto a oportunidades como a solicitudes. No basta con guardar o enviar un
borrador: un administrador debe aprobarlo.

**Comportamiento provisional para evaluar:** un perfil completo puede publicar y
responder mientras espera su verificación profesional. La verificación identifica
el estado y no bloquea acciones por sí sola. Falta confirmar si se exigirá para
alguna operación. Una suspensión sí bloquea el acceso a las operaciones de la API.

El contacto del perfil es privado. Solo se comparte el contacto escrito expresamente
en una publicación visible para la contraparte, o en una propuesta privada entre sus
participantes. Los listados no muestran contactos. Falta validar esta política con
el cliente antes de abrir el servicio a usuarios reales.

Cada cuenta elige un perfil profesional una vez; no se permite cambiarlo desde la
interfaz. Los roles adicionales se asignan aparte. Una propuesta por PR y solicitud,
sin edición posterior. Un contenido activo no se edita: se cierra y se crea otro;
un contenido rechazado puede corregirse y volver a enviarse como borrador. Estas
reglas deben revisarse si se necesita historial, reapertura o varios perfiles.

## Validación realizada y límites

Compilación de ambos proyectos y prueba de integración con PostgreSQL real. Se
comprueba que pendiente/borrador no sean descubribles, aprobación, búsqueda,
propiedad, contactos privados, propuestas concurrentes, roles y revocación,
suspensión, auditoría y protección CSRF. La prueba sustituye Auth0 únicamente en el
host de pruebas. Se revisaron visualmente el perfil, borrador y moderación en una
base aislada. En esta ampliación se crearon seis cuentas explícitas de demostración
en Auth0, con credenciales separadas guardadas en User Secrets.

La transferencia real y CORS de R2 están pendientes por falta de configuración.
Se configuró y confirmó el acceso de la cuenta administradora inicial en el equipo
de desarrollo. En otros equipos se debe configurar su identidad exacta siguiendo
README. El administrador entra al panel sin completar un perfil PR o periodista;
ese perfil es opcional para participar también como profesional.
No hay alojamiento contratado ni despliegue.

## Próximas decisiones

1. Confirmar bloqueo por verificación, política de contacto y cambios de perfil.
2. Validar con clientes formularios, taxonomía, filtros y reglas de propuestas.
3. Configurar R2 privado y probar carga/descarga, fallos, cuotas, limpieza de cargas
   incompletas, inspección del contenido y retención antes de habilitarlo al público.
4. Elegir alojamiento, base gestionada, respaldos/restauración, secretos, dominio,
   HTTPS, claves persistentes de cookies y observación de errores.
5. Definir límites de uso y protección contra abuso; realizar pruebas de carga y
   revisión de seguridad antes de producción. La limitación por frecuencia no está
   implementada aún.
6. Evaluar búsqueda por similitud/recomendaciones a partir de datos reales. El MVP
   usa PostgreSQL único; no hay motor semántico ni base distribuida.
7. Correos y avisos permanecen fuera del alcance actual. Cuando se retomen, definir
   eventos, preferencias y procesamiento diferido con reintentos.

Los documentos originales de la raíz son referencia de alcance y estimaciones;
no implican que todos los RF originales estén completos en esta entrega.
