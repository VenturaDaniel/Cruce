# Funcionalidad del MVP y revisión manual

## Perfiles y permisos

| Capacidad | PR | Periodista | Administrador base |
|---|---|---|---|
| Completar perfil y consultar contenido de contraparte | Sí | Sí | Si elige perfil profesional |
| Crear oportunidades | Sí | No | Solo con perfil/permiso adicional |
| Crear solicitudes | No | Sí | Solo con perfil/permiso adicional |
| Responder solicitudes | Sí | No | Solo con permiso y perfil completo |
| Revisar perfiles | No | No | profiles.verify |
| Aprobar/rechazar/retirar contenido | No | No | content.moderate |
| Atender reportes | No | No | reports.manage |
| Crear/desactivar categorías | No | No | categories.manage |
| Crear/editar/desactivar etiquetas | No | No | tags.manage |
| Gestionar roles y acceso | No | No | users.manage |
| Consultar registro administrativo | No | No | audit.read |

El rol PR contiene opportunities.create y requests.respond. Periodista contiene
requests.create. Administrador contiene los siete permisos administrativos. Se pueden
crear roles adicionales combinando permisos existentes y asignarlos a otras cuentas.
Crear una operación nueva requiere implementarla y agregar su permiso mediante
migración; no basta con inventar un nombre en la interfaz. El panel de usuarios se
consulta con profiles.verify; para gestionar acceso desde ese panel también se
requiere users.manage. Los permisos se resuelven en servidor en cada petición.

Las cuentas con permisos administrativos entran al inicio de administración sin
elegir PR o periodista. En Mi cuenta pueden añadir un perfil profesional opcional
para participar también en publicaciones o propuestas. La verificación profesional
solo se muestra cuando existe ese perfil y no condiciona el acceso administrativo.

## Recorrido de revisión

1. Entra con una cuenta PR y completa nombre, organización y tipo de perfil.
   El contacto privado y la evidencia no deben aparecer en el perfil visible.
2. Crea una oportunidad, previsualiza y guarda. Debe quedar en Borrador.
3. Envía a revisión. Debe quedar Pendiente de revisión y no aparecer a periodistas.
4. Entra con el administrador designado. Revisa la publicación y aprueba indicando
   un motivo. Repite con rechazo para comprobar corrección y reenvío del borrador.
5. Con una cuenta periodista, busca la oportunidad por palabra y categoría. Abre
   el detalle y verifica los campos y el contacto explícitamente autorizado.
6. Crea una solicitud de fuente con el periodista. Envía y aprueba con administración.
7. Con PR, envía una propuesta. Comprueba su bandeja y la del periodista destinatario.
   Una tercera cuenta no debe ver la propuesta. No se admite duplicarla.
8. Cierra la solicitud como resuelta. Debe desaparecer del descubrimiento y bloquear
   nuevas propuestas. Los participantes conservan su historial autorizado.
9. Reporta contenido y atiéndelo con administración. Comprueba la auditoría.
10. Asigna a otra cuenta un rol adicional moderador con content.moderate. Comprueba
    acceso y revocación. La API aplica el cambio en la siguiente petición; los botones
    de una sesión abierta se actualizan al recargar el panel.
11. Suspende una cuenta de prueba; no debe poder continuar operando en la API.

Esta revisión usa cuentas propias del tenant de desarrollo; no hay una contraseña
universal ni cuentas de prueba incorporadas. Los tests automatizados crean identidades
solo en el host aislado de pruebas, sin permitir esos accesos en la web normal.

## Estados

Borrador → pendiente → activa o rechazada. Rechazada → editar → borrador → pendiente.
Activa o pendiente → cerrada; una solicitud también puede quedar resuelta.
Administración puede retirar contenido pendiente, activo, cerrado o resuelto.
Una activa con fecha límite pasada se presenta como vencida y deja de admitir
nuevas propuestas, sin necesidad de un proceso programado.

El panel muestra la decisión y su observación; no se envían avisos por correo.
La verificación profesional y la moderación de contenido son revisiones distintas.

## Etiquetas y visualización

Administración mantiene el catálogo desde Etiquetas. Los autores seleccionan hasta
ocho etiquetas en el formulario. #TI y #Cultura están disponibles inicialmente.
Se aceptan letras, números, guiones y guiones bajos; el filtro es exacto e ignora
mayúsculas. Una etiqueta desactivada deja de ofrecerse para nuevas asociaciones y
se conserva en el historial. Solo administración puede crear y editar el catálogo.

Los resultados de publicaciones y solicitudes se muestran en lista o cuadrícula,
con paginación y tamaños de 6, 12 o 24 por página. El modo claro/oscuro y la vista
elegida se guardan localmente en ese navegador. En móvil, el menú se despliega con
un botón y las tarjetas pasan a una columna. Los iconos son SVG locales, sin CDN.

Moderación admite palabras clave, estado y etiqueta; Usuarios permite nombre u
organización, rol y verificación. Volver desde el detalle conserva filtros y página.
Las solicitudes muestran al autor cuántas respuestas recibió; el PR ve si ya
respondió y puede abrir su propuesta. Los totales privados de respuestas no se
exponen a otras cuentas. El historial administrativo muestra el nombre del actor.

Los formularios de publicaciones y propuestas avisan antes de abandonar cambios
sin guardar. Las peticiones tardías de una pantalla anterior no cambian la pantalla
actual. Las escrituras se bloquean mientras se confirma la operación; si la conexión
falla se pide actualizar antes de reenviar. No se reintentan escrituras automáticamente.
