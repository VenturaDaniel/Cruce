# Presentación de CRUCE · 6 de diciembre de 2026

Objetivo: demostrar cómo una oportunidad o necesidad llega a la persona adecuada,
con revisión previa, perfiles diferenciados y contacto compartido expresamente.
Duración orientativa: 10–12 minutos. No requiere diapositivas ni firmas.

## Antes de presentar

1. Usa este equipo: los datos PostgreSQL y las credenciales locales no viajan con Git.
2. Abre Docker Desktop y espera a que termine de iniciar.
3. En PowerShell, desde la carpeta del proyecto:

```powershell
pwsh -File ./scripts/Prepare-Demo.ps1
```

El comando comprueba herramientas, configuración, seis identidades de ejemplo y
conectividad con Auth0. Inicia PostgreSQL, guarda un respaldo local y arranca CRUCE
si todavía no está ejecutándose. Si necesitas regenerar la compilación, detén antes
el servidor y usa `-Rebuild`. No cambia ni reinicia las publicaciones de ejemplo.

4. Abre https://localhost:7240/. Mantén la terminal del servidor abierta.
5. Ten preparadas tres sesiones en navegadores o perfiles separados: administrador,
   pr1@demo.cruce.test y periodista1@demo.cruce.test. Varias pestañas del mismo
   perfil comparten la sesión: no sirven para mantener roles diferentes a la vez.
6. Consulta las contraseñas solo en tu terminal local con Show-DemoAccess.ps1 -Reveal;
   cierra esa salida antes de compartir pantalla. El administrador conserva su clave.
7. Comprueba antes la entrada con cada cuenta. Internet es necesario para Auth0,
   aunque la aplicación y la base estén en este equipo. /health/ready comprueba
   configuración de acceso y migraciones PostgreSQL, no sustituye la prueba de login.

## Recorrido sugerido

| Tiempo | Cuenta | Qué mostrar | Mensaje para el cliente |
|---|---|---|---|
| 0–2 min | Administrador | Inicio, usuarios y filtros PR/periodista | Cada perfil tiene un propósito y permisos propios. Administración no requiere ser PR ni periodista. |
| 2–3 min | Administrador | Etiquetas, #TI y #Cultura; moderación por estado y etiqueta | La comunidad organiza sus temas y revisa cada publicación antes de que sea visible. |
| 3–5 min | Periodista 1 | Explorar oportunidades, filtrar #TI, lista/cuadrícula, abrir detalle y volver | El periodista encuentra fuentes y oportunidades relevantes sin perder sus filtros. |
| 5–7 min | PR 1 | Solicitudes de periodistas, detalle de IA y empleo, Ver mi propuesta | El PR responde con una fuente y una explicación de su pertinencia. No se admiten propuestas duplicadas. |
| 7–9 min | Periodista 1 | Respuestas recibidas y Ver solicitud | La respuesta y su contacto son privados entre emisor y destinatario. |
| 9–10 min | Cualquiera | Claro/oscuro, pantalla móvil, navegación y Actualizar | El espacio se adapta al dispositivo y conserva la preferencia de visualización. |
| 10–12 min | Administrador | Registro de actividad y próximos acuerdos | Las decisiones de moderación quedan registradas. |

## Si quieres crear contenido en vivo

Usa una nueva solicitud identificada como “[Presentación]”, con fecha futura y
etiqueta activa. Guarda el borrador, envíalo a revisión y apruébalo desde la cuenta
administradora. Después actualiza la búsqueda del PR y envía una propuesta a esa
nueva solicitud. Finalmente actualiza Respuestas recibidas del periodista.

No uses las solicitudes existentes para enviar otra propuesta del mismo PR: ya
tienen una postulación de ejemplo. La aplicación lo indica antes de mostrar el
formulario. No cambies roles ni suspendas las cuentas con las que estás presentando.

## Qué está listo y qué comunicar como pendiente

Listo: seis perfiles reales en Auth0 de desarrollo, tres oportunidades, tres
solicitudes aprobadas, tres postulaciones, nueve etiquetas y los paneles de
administración. Hay pruebas de autorización, privacidad, filtros, estados y
concurrencia. La revisión visual de esta entrega se hizo con la cuenta administradora;
los recorridos de permisos PR/periodista también están cubiertos por pruebas API
con identidades aisladas, sin accesos alternativos en la aplicación normal.

R2 todavía necesita credenciales y prueba real de archivos. Su carga permanece
oculta mientras no esté configurado. Los correos del producto están omitidos por
acuerdo. No presentar chat, pagos, similitud semántica o despliegue público como
funciones terminadas. La verificación profesional pendiente no bloquea publicar:
esa política continúa por confirmar con el cliente.

## Recuperación si algo falla

- Si no abre la web, revisa la terminal y ejecuta Prepare-Demo.ps1 con Docker abierto.
- Si el acceso de Auth0 caducó, entra desde CRUCE con Iniciar sesión; evita URLs
  antiguas del formulario de Auth0.
- Si una búsqueda está vacía, revisa estado, etiqueta y fecha; las publicaciones
  pendientes no aparecen al profesional de la contraparte.
- Si una operación queda sin confirmación por red, pulsa Actualizar antes de repetirla.
- Si aparece conflicto de versión, vuelve al detalle y repite la acción sobre la
  versión actual. No se sobreescribe automáticamente lo revisado por otra persona.

Los respaldos están en .tools/backups y quedan fuera de Git. Se verificó una
restauración en una base temporal conservando la base principal. Para recuperar
datos reales, detener el servidor y restaurar primero en una base separada; no
ejecutar una restauración destructiva sobre cruce durante la presentación.
