# Changelog

Registro de los cambios de Pinta. Cada push añade sus cambios en **Sin publicar**; al fusionar un hito en `main`, esa sección pasa a llevar el nombre del hito, la fecha y el PR.

Formato basado en [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/). Secciones por entrada: **Añadido**, **Cambiado**, **Corregido**, **Eliminado**. Cada línea dice qué cambia para quien usa o desarrolla Pinta y, si aplica, la historia (`A1.8`) o el documento afectado.

## Sin publicar

### Paquetes de .NET

#### Corregido

- Paquetes de ASP.NET Core, Identity y EF Core de 10.0.13 a 10.0.16 por los avisos de seguridad GHSA-47j5-f64q-w7xc y GHSA-fq9x-gv3c-8fxr: con ellos el build fallaba en CI, porque NuGet trata los avisos como errores.

### Analítica de visitas

#### Añadido

- Visitas a la web con Umami, alojado en Railway con su propia base: páginas vistas, visitantes, país, dispositivo y procedencia, sin cookies ni IP. Se activa con `UMAMI_SCRIPT_URL` y `UMAMI_WEBSITE_ID` en `web`; solo se envía la ruta limpia, sin parámetros ni el token de `/valorar` (`docs/deploy-production.md`, «Analítica de visitas»).
- Privacidad y Cookies explican las estadísticas de visitas en pt, es y en.

### Alta de pintor con un email ya usado

#### Corregido

- Invitar pintor (A4.1): si el email ya tiene una cuenta (de cliente, admin o pintor), el aviso sale debajo del email y explica que hay que usar otro o eliminar antes esa cuenta, en lugar del genérico «Este email já está registado» (`docs/screens.md`, «Pintores»).

### Ajustes tras el primer pago real

#### Cambiado

- Pantalla 10, precio confirmado (C5.2): un bloque destacado «Hoje paga só o sinal» con el importe de la señal y el resto, y el botón lleva el importe («Aceitar e pagar o sinal · 1,85 €»), para que el total no se lea como lo que se paga hoy.

#### Corregido

- Borrador del admin (A2.7): el error del motivo del ajuste manual (y del subtotal) sale debajo de su campo, no arriba con el nombre técnico `adjustmentReason`.

### Despliegue de producción

#### Corregido

- La API ya no registra cada consulta SQL de Npgsql: al arrancar sobre una base vacía superaba el límite de 500 logs/s de Railway y se perdían mensajes.
- `docs/deploy-production.md`: variables de `minio` necesarias (`PORT`, `RAILWAY_RUN_UID`, región) y las de `Bootstrap__Admins` como dos variables (nombre y email).

### Un solo entorno en Railway

#### Cambiado

- El entorno de Railway de la Demo pasa a ser producción, con `Postgres` y `minio` nuevos y vacíos; la Demo pública se retira hasta que haya ingresos para un staging (`docs/deploy-production.md`, `docs/deploy-railway.md`).

### Textos legales

#### Añadido

- Borrador de **Termos**, **Privacidade** y **Cookies** en pt, es y en (`web/src/content/legal/index.ts`), para revisar con el asesor: señal del 30 %, validez de 15 días, cancelación (100 % con 7 días o más, 50 % con menos), libre resolución, garantía legal, RAL (CACCL Lisboa), proveedores (Stripe, Railway, Resend, Cloudflare, Google), retención de 2 años y cookies técnicas reales. Contacto `ola@olapinta.pt`; morada y NIPC desde el pie.

### Seguridad: correcciones de la auditoría de 2026-11-30

#### Corregido

- **SEC-01 · Web Push:** solo se aceptan y se llaman los servicios de push de los navegadores (Google, Mozilla, Apple y Microsoft), por HTTPS y sin seguir redirecciones; otra URL da 422 y una ya guardada se borra sin llamarla. Máximo 10 dispositivos por usuario.
- **SEC-02 · Login con Google:** nunca se une a una cuenta de admin. Si se une a una cuenta que no confirmó su email, primero le quita la contraseña y cierra sus sesiones.
- **SEC-03 · Evidencia:** al confirmar una subida propia, el archivo pasa a `sealed/…`, donde ninguna URL de subida puede sobrescribirlo, con su SHA-256 guardado (migración `AddMediaFileHash`). Un archivo del protocolo vale solo para una de sus dos firmas.
- **SEC-04 · Lectura de archivos:** el cliente solo obtiene URLs de sus fotos y de las de avance y resultado; nunca de incidencias, visitas, documentos ni capturas.
- **SEC-06 · Proxy:** un solo salto y, con `ForwardedHeaders__KnownNetworks`, solo desde la red indicada.
- **SEC-07 · Privacidad en el navegador:** la PWA ya no guarda páginas con token o parámetros (y borra la caché anterior); los tickets guardan la ruta sin parámetros.
- **SEC-09 · Webhook de Stripe:** se rechaza sin firma antes de leer el cuerpo (máximo 256 KB), se comprueba el modo live/test y un intent con otro importe o moneda no marca el pago.
- **SEC-10 · Dependencias:** Next.js y `eslint-config-next` 16.4.6; `body-parser`, `hono` y `@hono/node-server` forzados a versiones corregidas. Queda `minimatch` (solo desarrollo, requiere versión mayor).
- **SEC-11 · Cabeceras:** `nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy` (`no-referrer` en páginas con token), HSTS, `Permissions-Policy` y una CSP en modo informe.
- `docs/deploy-production.md`: copias de MinIO junto a las de PostgreSQL y su restauración conjunta; cómo pasar la CSP a obligatoria.

#### Añadido (SEC-08 · cuentas privilegiadas)

- **Verificación en dos pasos obligatoria para admins** (S1): TOTP con cualquier app de autenticación, con QR o clave manual, y 10 códigos de recuperación de un solo uso que se muestran una vez («Descargar .txt» y «Copiar»). Mientras un admin no la active, el área admin solo muestra su configuración bajo una banda fija, y la API (también `/hangfire`) responde `403 two_factor_setup_required`; los recibos y las URLs de archivos tampoco le cuentan como admin. En Ajustes, bloque «Segurança» con los códigos que quedan y «Gerar novos códigos».
- **Login en dos pasos:** con la verificación activa, `POST /api/auth/login` responde `401 two_factor_required` y la tarjeta de «Entrar» pide el código de la app o uno de recuperación (`POST /api/auth/login/2fa`). Los códigos fallidos cuentan para el bloqueo de 5 intentos.
- **Reautenticación** (`POST /api/auth/reauthenticate`): anonimizar una cuenta, restablecer la demo, importar el catálogo, marcar pagado a un pintor y cancelar con reembolso exigen contraseña o código de los últimos 10 minutos (el login cuenta); si no, `403 reauthentication_required` y la web abre «Confirme a sua identidade» y repite la operación.
- **Cambio de email verificado** (C5.8): `PUT /api/me` con un email nuevo pide la contraseña actual, avisa al email actual y deja el nuevo en `newEmail` hasta abrir el enlace enviado a esa dirección (`/{locale}/confirmar-cambio-email`, `POST /api/auth/confirm-email-change`, migración `AddUserNewEmail`). Cambiar la contraseña anula el cambio pendiente; una cuenta solo con Google no puede cambiarlo.

#### Cambiado (SEC-08)

- Las sesiones de admin terminan 12 horas después del login aunque se usen; las de clientes y pintores siguen en 14 días renovables. Las sesiones de admin abiertas antes de este cambio se cierran una vez.
- `GET /api/auth/me` incluye `twoFactorEnabled`; `GET /api/me`, `newEmail` y `hasPassword`.
- Errores nuevos en `docs/api.md`: `two_factor_required`, `invalid_two_factor_code`, `two_factor_setup_required` y `reauthentication_required`.

### Listo para producción

#### Añadido

- Entorno `Production` (`docs/deploy-production.md`): al arrancar aplica las migraciones, crea el catálogo base si está vacío y las cuentas de admin de `Bootstrap__Admins` sin contraseña (cada socio la crea con «¿Olvidaste tu contraseña?»). Nunca datos de demo ni restablecimiento.
- Pie en Inicio y en las páginas legales con enlaces a **Termos**, **Privacidade** y **Cookies** (`/{locale}/termos`, `/privacidade`, `/cookies`), los datos de la empresa y el enlace al **Livro de Reclamações**. Los textos se pegan en `web/src/content/legal/index.ts`; mientras falten, la página dice que están en preparación.
- `GET /api/company`, público, con nombre, NIF y morada de la empresa.

#### Cambiado

- Todos los entornos aplican las migraciones al arrancar (antes, solo `Development` y `Demo`).
- La Demo pasa a `demo.olapinta.pt` (`docs/deploy-railway.md`).

### Tickets de soporte

#### Añadido

- Módulo nuevo **Support** (esquema `support`, tablas `tickets` y `ticket_messages`; migración `AddSupportTickets`), con su entrada en los tests de arquitectura.
- **Reportar un problema** en el menú de cuenta de clientes y pintores (T1.1): «Qué ha pasado» (10–2000 caracteres) y una captura opcional; la página y el navegador se adjuntan solos. Máximo 5 al día por usuario (hora de Lisboa); el sexto responde `429 rate_limited` con un mensaje claro.
- **Mis tickets** en `/{locale}/soporte` (T1.2): sus tickets con la conversación y la captura, y respuesta mientras está abierto. Cuando Pinta responde, aviso `ticket_answered` y email `TicketAnsweredEmail`.
- **Admin › Tickets** (A6.1): pestañas «Abiertos» y «Cerrados», del más antiguo al más reciente, y detalle con usuario, rol, página, navegador, captura y conversación; «Responder», «Cerrar» y «Reabrir». Avisos `ticket_opened` y `ticket_replied` a los admins.
- API: `/api/support/*` (cliente y pintor) y `/api/admin/tickets/*` (`docs/api.md`). Contexto de media `support_screenshot`.

### Valoraciones de los clientes

#### Añadido

- Los clientes valoran al pintor de 1 a 5 estrellas con un comentario opcional (C5.9). Al cerrarse el trabajo se crea un enlace de un solo uso `/{locale}/valorar/{token}`, sin necesidad de iniciar sesión, que llega por email (`ReviewRequestedEmail`), como aviso (`review_requested`) y como botón «Valorar» en el trabajo.
- El pintor tiene «Pedir valoración» en sus trabajos cerrados sin valorar: comparte el enlace con la hoja de compartir del móvil o lo copia (P2.4). Cuando el cliente valora, el pintor y los admins reciben `review_received`.
- Los clientes ven junto al pintor asignado su media, el número de valoraciones y los últimos cinco comentarios visibles.
- En la ficha del pintor, la tarjeta «Valoraciones de clientes» con la media y cada valoración; el admin puede ocultar un comentario ofensivo y volver a mostrarlo, y su nota sigue contando (A4.4).
- API: `GET`/`POST /api/reviews/{token}` (públicos), `GET /api/admin/painter-reviews?painterId=` y `POST /api/admin/painter-reviews/{id}/hide|show`; `reviewUrl` en los detalles del trabajo del cliente y del pintor. Migración `AddReviews` (`jobs.reviews`).

### Documentos del pintor en regla

#### Añadido

- Tres tipos nuevos de documento del pintor (A4.3): **identificación** (Cartão de Cidadão o pasaporte), **certidão de não dívida de Finanças** y **certidão de não dívida de Segurança Social**. Las alertas semanales de caducidad ya los incluyen.
- En la ficha del pintor, la lista **«Para estar en regla»**: NIF, IBAN, identificación, seguro, alta de actividad y las dos certidões, cada uno «Al día», «Caduca pronto» (30 días o menos), «Caducado» o «Falta», con el resumen «N de 7 al día». Es informativa: no bloquea la activación ni las ofertas.
- Migración `WidenPainterDocumentKind`: la columna `painters.documents.kind` pasa a 40 caracteres para el tipo más largo.

### Protocolo firmado al empezar y al entregar

#### Añadido

- El protocolo del trabajo se firma dos veces y cada firma se registra aparte (P2.3): la **de inicio**, desde «Programado», y la **de entrega**, desde «En curso». El pintor sube una foto o PDF de cada una; el admin puede marcar cualquiera como «Recibido en persona». Es obligatorio pero nunca bloquea el trabajo.
  - **Pintor:** banda ámbar mientras falte una firma; al pulsar «Empezar trabajo» sin la de inicio, un recordatorio con «Empezar igualmente»; el diálogo de «Marcar como terminado» recuerda la de entrega.
  - **Admin:** filtro e insignia «Sin protocolo» en Trabajos (`missingProtocol=true`) y el estado de las dos firmas en la pestaña Asignación.
  - **Avisos:** `protocol_start_missing` y `protocol_delivery_missing` al pintor y a los admins cuando el trabajo empieza o termina sin esa firma.
  - **Cliente:** tarjeta «Protocolo firmado» en su trabajo con los archivos de las dos firmas (`GET /api/jobs/{id}/protocol`).
- API: `stage=start|delivery` en `upload-url`, `submit` y `receive-in-person` (por defecto `delivery`); la respuesta del protocolo añade `missing` y el objeto `start`. Migración `AddProtocolStartSignature`.

#### Cambiado

- La firma de entrega ya puede subirse desde «En curso» (antes, solo con el trabajo terminado), para hacerlo el último día antes de marcarlo como terminado.

### Exportar e importar el catálogo

#### Añadido

- Admin › Ajustes › **Catálogo de precios** (A1.9): «Exportar catálogo» descarga un JSON con pinturas, superficies, tallas, ocupación, partidas extra, cobertura y configuración; «Importar catálogo» lo carga en otro entorno tras una confirmación. Sirve para llevar los precios de la Demo a Producción.
  - API: `GET /api/admin/catalog/export` y `POST /api/admin/catalog/import` (solo admin). La importación crea o actualiza por clave (la cobertura por prefijo), sobrescribe la configuración y no borra nada, en una sola transacción; un archivo con errores devuelve 422 por campo y no guarda nada (`docs/api.md`).

### Email real con Resend

#### Añadido

- Nuevo proveedor de email `ResendApi` para entregar los correos de verdad en producción, por la API HTTPS de Resend, ya que Railway bloquea el SMTP. Se activa con `Email__Provider=ResendApi`, `Email__ResendApi__ApiKey` y `Email__From` (`Pinta <ola@olapinta.pt>`), con el dominio verificado en Resend mediante registros DNS en Cloudflare. Mailtrap sigue disponible para el entorno Demo (`docs/integrations.md`, `docs/deploy-railway.md`).

### Protocolo de trabajo y entrega

- Al aceptar una oferta se genera un PDF de Pinta con el trabajo acordado, las firmas iniciales y la lista de comprobación y firmas de entrega. El pintor puede subirlo una vez firmado o entregarlo en persona para que administración confirme su recepción. El documento funciona de forma independiente al cierre y al cobro.

### El push sigue a la sesión

#### Corregido

- Tras cerrar sesión, el móvil seguía recibiendo los avisos push de la cuenta con la que se había activado. Ahora, al cerrar sesión, la web borra en el servidor la suscripción de ese dispositivo antes de salir. Al volver a entrar, con esa cuenta o con otra, el dispositivo se registra de nuevo a nombre de quien entra, sin volver a pedir permiso (`docs/integrations.md`).

### Precios sin IVA y factura sin NIF

#### Añadido

- **Precio sin IVA** debajo del precio con IVA, en pequeño, para que se vea más accesible: en la barra del constructor, en la estimación, en «Solicitud enviada», en Mis trabajos y en el precio cerrado. El precio con IVA sigue siendo la cifra principal, porque la ley portuguesa de indicación de precios lo exige a particulares.
  - En los rangos estimados se calcula con el IVA del catálogo: `GET /api/catalog` devuelve ahora `vatPct`.
  - En el precio cerrado es exacto: el total menos su IVA.
  - Ver `docs/screens.md`, «Precios con y sin IVA».

#### Cambiado

- **Factura sin NIF.** El paso de la cuenta pregunta «Factura» con dos opciones: «Sin NIF», marcada por defecto, que emite la factura a nombre de consumidor final sin pedir más datos, y «A nombre de una empresa», que pide NIF y nombre fiscal. Antes había una sola casilla. Toda venta lleva factura (`docs/screens.md`, pantalla 7).

### Nombres de las pinturas

#### Cambiado

- Las pinturas de interior pierden «plástica» y la de exterior la gana, porque es la que protege de la humedad (feedback del 18-11-2026):
  - «Plástica mate» → «Mate» (pt «Tinta mate», en «Matte paint»);
  - «Plástica satinada» → «Satinada» (pt «Tinta acetinada», en «Satin paint»);
  - «Exterior acrílica» → «Plástica de exterior» (pt «Tinta plástica de exterior», en «Exterior plastic paint»).

  Cambian el catálogo sembrado y `docs/pricing-engine.md`. Los precios no cambian. En Railway, los nombres nuevos aparecen al restablecer la demo, o se editan a mano en Admin › Precios › Pinturas.

### Icono de las notificaciones

#### Corregido

- En Android, la notificación push mostraba un recuadro blanco en la barra de estado: el icono pequeño era el logo a color, y Android solo usa su silueta. Ahora es un icono monocromo con la «p» y el punto de Pinta, en blanco sobre fondo transparente (`badge-96.png`, generado con `tools/pwa_icons.py`). La notificación vibra dos veces, y la caché del service worker pasa a `pinta-v3`.

### Una oferta abierta por trabajo

#### Cambiado

- Solo puede haber una oferta abierta por trabajo (A3.2). Antes, enviar otra retiraba la anterior sin avisar. Mientras el pintor no responde, la pestaña Asignación muestra a quién se envió, para qué fecha y desde cuándo, y en lugar del formulario aparece «Retirar oferta». Tras retirarla, o si el pintor la rechaza, se puede enviar otra.

#### Añadido

- «Retirar oferta», con confirmación: el pintor recibe el aviso «oferta retirada» y deja de verla. En la API, `POST /api/admin/jobs/{id}/assignments/{assignmentId}/withdraw`; enviar una segunda oferta responde 409 `offer_open` (`docs/api.md`).

### Avisos: arreglos tras probarlos en Railway

#### Corregido (segunda tanda)

- El push seguía sin llegar porque el servidor no tenía registrado ningún dispositivo. Restablecer la demo vacía las suscripciones, pero el móvil conserva la suya, así que el interruptor seguía en «activado» sin que nada se enviara. Ahora, al abrir la app, el dispositivo vuelve a registrar su suscripción si tiene permiso (sin duplicarla), y cada envío queda en el log con el número de dispositivos.

#### Añadido

- Invitación a activar los avisos: en móviles y tabletas con sesión, si el push se puede activar y aún no lo está, aparece una vez la tarjeta «¿Te avisamos en este móvil?», con un texto para cada rol. «Activar avisos» lanza el permiso del sistema, que el navegador solo enseña tras un toque, y «Ahora no» la oculta 14 días (`docs/screens.md`, «Avisos»).

#### Corregido

- No llegaba ninguna notificación push: el servicio rechazaba el `Push__Subject` de Railway porque era un email sin `mailto:`. Ahora se le añade el prefijo, un valor no válido se cambia por `mailto:hello@pinta.pt` y se recortan los espacios de las claves.
- Al pulsar en el pintor un aviso de oferta, de oferta retirada o de trabajo cancelado, se abría el detalle, que dice «no encontrado» porque la oferta aún no es su trabajo. Ahora lleva a sus trabajos, en la pestaña Ofertas, tanto desde la campanita como desde el push.

### Avisos: campanita y notificaciones push

#### Añadido

- **Campanita** en la cabecera para admin, pintor y cliente, con el número de avisos sin leer, que se actualiza cada 30 s y al volver a la pestaña.
  - Su panel muestra los 20 últimos avisos, en el idioma de la interfaz y con hace cuánto llegaron, y ofrece «Marcar todo como leído», «Ver todos» y el interruptor de push.
  - Pulsar un aviso lo marca como leído y abre el trabajo en el área de cada rol.
  - La página `/avisos` muestra la lista completa (`docs/screens.md`, «Avisos»).
- **Qué recibe cada rol** (`docs/integrations.md`, «Avisos y notificaciones push»):
  - El admin, todo lo que pasa: solicitudes, preguntas, rechazos, pagos, ofertas aceptadas, rechazadas o sin respuesta, trabajos empezados y terminados, fotos de avance, incidencias, informes de visita, reembolsos, disputas, supresiones y alertas.
  - El pintor: ofertas nuevas y retiradas, visitas asignadas, trabajos cancelados y pagos transferidos.
  - El cliente: precio confirmado, a punto de caducar o caducado, pagos y referencia Multibanco, trabajo programado, fotos de avance, trabajo terminado, reembolsos, rechazo y visita programada.
  - Los datos de demo se siembran sin avisos.
- **Notificaciones push del navegador** con «Avisos en este dispositivo»: llegan aunque Pinta esté cerrada.
  - El permiso se pide solo al activar el interruptor.
  - En iPhone, solo con la app instalada en la pantalla de inicio.
  - El texto va en el idioma del usuario y, al pulsarla, se abre su pantalla.
  - Necesita las claves VAPID (`Push__PublicKey`, `Push__PrivateKey`, `Push__Subject`). Sin ellas, la campanita funciona igual y el interruptor no aparece.
- API: `GET /api/notifications`, `unread-count`, `read` y `read-all`; `GET /api/push/public-key`, `POST` y `DELETE /api/push/subscriptions`. El enum `NotificationKind` tiene 33 tipos (`docs/api.md`).
- Tablas `notifications.notifications` y `notifications.push_subscriptions`.
  - Los avisos leídos se borran a los 90 días.
  - El push se envía desde Hangfire con 5 reintentos, solo a usuarios con algún dispositivo suscrito, y las suscripciones caducadas se borran.
  - Paquete nuevo: `Lib.Net.Http.WebPush`.

#### Cambiado

- El PRD incluye ahora en el alcance los avisos en la app y las notificaciones push (`docs/prd-overview.md`).

### Actividad de los trabajos y entrada directa

#### Añadido

- La lista de trabajos del admin, el tablero y la exportación CSV se ordenan por la **última actividad**: cualquier cosa hecha con el trabajo lo sube arriba. Cuentan los cambios de estado, las ofertas y las respuestas del pintor, las incidencias, las fotos de avance, el borrador de precio y las preguntas del cliente. Se guarda en la nueva tabla `jobs.job_activity`, que la migración rellena con los trabajos existentes (A3.1, `docs/data-model.md`).
- Las tarjetas del tablero y las del móvil muestran el pintor y la última actividad. Si el trabajo solo tiene una oferta abierta, aparece ese pintor con la marca «oferta», también en la tabla y en el CSV.

#### Cambiado

- Al entrar sin una página de destino, cada rol va directamente a su inicio: el cliente a Mis trabajos, el pintor a sus trabajos y el admin a Revisión. Antes, el cliente y el admin iban a la portada (`docs/screens.md`, «Entrar»).

### Mejoras de la revisión

#### Añadido

- Contraseñas con un botón de ojo para mostrarlas u ocultarlas, y un campo «Repetir contraseña» que debe coincidir al crear o cambiar una contraseña: registro, cuenta del cotizador, nueva contraseña, alta del pintor y «Cambiar contraseña» en la cuenta. La repetición solo se comprueba en la web: la API no la recibe.
- El NIF se escribe con máscara («123 456 789») y se envía con sus 9 dígitos: cotizador, cuenta del cliente, alta del pintor y ficha del pintor en el admin.
- Calendario propio de Pinta en todos los campos de fecha, en lugar del selector del navegador: fechas preferidas del cotizador; filtros de trabajos, asignación, programación, costes, pagos y documentos del pintor en el admin. Muestra la fecha escrita en el idioma, respeta mínimo y máximo y se maneja con teclado (`docs/screens.md`, «Formularios»).
- «Hacer foto»: en móviles y tabletas, cada bloque de fotos abre la cámara directamente, además de «Elegir archivos». Funciona en las fotos del cliente (C3.1) y en las del pintor: avance, incidencias, resultado y visita.
- Ilustración en las páginas 404 y 500: una brocha triste junto a una gota de pintura (404) o junto al bote volcado (500), con los colores del tema.

#### Cambiado

- Entrar, crear cuenta, recuperar, nueva contraseña y alta del pintor tienen una presentación nueva. En escritorio hay un panel de marca con la casa, el titular y tres promesas junto a la tarjeta del formulario; en el móvil, solo la tarjeta.
- El logo lleva al inicio de cada rol cuando hay sesión: Mis trabajos para el cliente, los trabajos del pintor o Revisión para el admin. Sin sesión, lleva a la portada.
- Al cancelar, el diálogo del cliente muestra primero y en grande el importe que se devuelve, sobre un panel verde si es toda la señal y ámbar si es una parte, con la regla aplicada debajo (C5.6).
- En el trabajo del pintor, las fotos de avance y las incidencias van primero, y las fotos del resultado con «Marcar como terminado», al final. «Enviar fotos» es ahora un botón principal (P2).
- Los textos de las peticiones llegan a la API sin espacios al principio ni al final: el filtro de validación los recorta antes de validar, salvo contraseñas, tokens y secretos. La web también recorta los emails pegados.

### Arreglos del recorrido en Railway

#### Cambiado

- El control de tema de la cabecera es ahora un botón: cada toque pasa al tema contrario del que se ve (claro ↔ oscuro). Hasta el primer toque se sigue el tema del sistema. Ya no hay panel con Sistema, Claro y Oscuro (`docs/screens.md`, «Cabecera» y «Tema»).
- En la portada, con sesión iniciada, el menú de usuario se sustituye por un enlace con texto al área de cada rol: «Mis trabajos» para cliente y pintor, «Panel» para el admin (`docs/screens.md`, «Cabecera»).
- Los avisos de error se cierran solos a los 8 s, en lugar de quedarse hasta pulsar la ×, que se mantiene (`docs/screens.md`, «Estados globales»).
- Finanças: el mes se elige en una lista con los últimos 24 meses, con el nombre del mes en el idioma del admin (A5.1).

#### Corregido

- Cuando un trabajo deja «Señal pagada» (se programa a mano, se cancela, etc.), sus ofertas abiertas se retiran. El pintor ya no ve en «Ofertas» un trabajo que no puede aceptar, ni el aviso «Esta oferta ya no está disponible», y el aviso de 48 h sin respuesta lo ignora (P1.2, A3.3).
- Finanças: en Safari para Mac, el campo de mes era texto libre, y un mes escrito a medias rompía la página con un error 500 (A5.1).
- Las medidas exactas del constructor y las del borrador del admin solo admiten números y un separador decimal: las letras escritas o pegadas se descartan, y «4,2 m» queda en 4,2 (C2.4).

### Dependencias

#### Cambiado

- Aspire de 13.6.3 a 13.6.5 (SDK del AppHost, `Aspire.Hosting.PostgreSQL`, `Aspire.Hosting.JavaScript` y `Aspire.Npgsql`) por el aviso de seguridad grave GHSA-f7vh-h5g3-7jrh (CVE-2026-120006, elevación de privilegios en `Aspire.Hosting`); la build trata ese aviso como error y había dejado de compilar.

### Mejoras de interfaz

#### Añadido

- Cabecera nueva, la misma en todas las áreas (`docs/screens.md`, «Cabecera»): ya no es una barra, sino una píldora de cristal con el logo (en la portada, el logo y los enlaces de sección se quedan como estaban, sin píldora) y, a la derecha, dos controles redondos. **Idioma** abre un panel con PT, ES y EN; **Cuenta** abre un panel por rol (cliente: Mis trabajos, Cuenta, Salir; pintor: Mis trabajos, Pagos, Salir; admin: Panel, Salir) o, sin sesión, lleva a «Entrar». Cada panel crece desde su control y vuelve a él al cerrarse; los vecinos se apartan con él y, en el móvil, lo que tapa se desvanece. En el admin, la navegación queda en una barra lateral de cristal (escritorio) o bajo la cabecera (móvil).
- Material de cristal esmerilado (`docs/motion.md`): fondo fijo con dos brillos suaves de la marca, cabecera, barra lateral, menús, diálogos y hoja translúcidos con desenfoque. Con transparencia reducida pasan a casi opacos. Rellenos al 28 % (cabecera), 36 % (controles), 52 % (menús) y 64 % (diálogos y hoja, sobre un velo más suave del 20 %), con el texto siempre por encima de 4,5:1. Tokens de modo oscuro preparados, aunque la app sigue solo en claro.

- **Modo oscuro** (`plans/011-dark-mode.md`): paleta oscura con el mismo matiz verde azulado de la marca y todo el texto por encima de 4,5:1. Se elige en la cabecera con un tercer control (sol o luna) cuyo panel ofrece Sistema, Claro y Oscuro; por defecto sigue al sistema. La elección se guarda en el navegador y la página se pinta ya en el tema elegido, sin destello. El pago con Stripe usa también su tema oscuro.

#### Cambiado

- Los colores que estaban escritos a mano en los componentes pasan a tokens con versión clara y oscura (texto verde intenso, líneas del esquema, paredes sin pintar, avisos amarillos, insignias de estado); el botón destructivo tiene su propio color de texto. Las muestras de pintura, el visor de fotos y la página de error global conservan sus colores a propósito.

#### Eliminado

- El selector de idioma de tres botones (`LocaleSwitcher`): lo sustituye el control de idioma de la cabecera.

#### Corregido

- Al cerrar un diálogo o la hoja del editor, el foco vuelve a lo que lo abrió (el botón «Continuar», la tarjeta de la estancia, el botón ⋯ o el lápiz); antes caía al principio de la página y quien usa teclado o lector de pantalla perdía su sitio. Nuevo hook `useReturnFocus` para los diálogos de Radix controlados por estado.
- Los botones que muestran que una acción está en curso (entrar, registrarse, guardar, pagar, enviar…) ya no cambian de tamaño: el texto se desvanece y el spinner aparece en su centro, en vez de empujar el texto. Nueva prop `pending` en `Button`, que además lo deshabilita y marca `aria-busy`; usada en 20 botones de 16 pantallas.
- Carga con esqueletos en el resto de pantallas, como pide `docs/screens.md`: áreas del cliente y del pintor, detalle del trabajo (cliente, pintor y admin), visita técnica, cuenta, ficha del pintor, alta del pintor, pagos al pintor, pagos del trabajo en el admin, solicitudes de borrado y cobertura. Nuevo `DetailSkeleton`. Los procesos (preparar o esperar un pago, confirmar el email, buscar pintores) siguen con spinner y texto.

### Despliegue en Railway (entorno Demo)

#### Añadido

- Entorno **Demo** en Railway: la demo accesible en internet con PostgreSQL, MinIO, la API privada y la web pública, Stripe en modo test y los emails en un buzón SMTP de pruebas. Guía paso a paso, variables y comprobación en `docs/deploy-railway.md`.
- Dockerfiles de la API (`src/Pinta.Api/`), de la web (`web/`, `next build` + `next start`, con `API_URL` como argumento de build porque Next.js fija los rewrites al construir) y de MinIO (`deploy/minio/`).
- `/alive` responde en todos los entornos (healthcheck de Railway); `/health`, también en Demo.
- Emails por HTTPS a la API del Sandbox de Mailtrap (`Email__Provider=MailtrapApi`, con token e inbox), porque Railway bloquea el SMTP saliente y los envíos caducaban al conectar. Timeout de 30 s y un error de Mailtrap cuenta como fallo, así que el outbox y los reintentos de Hangfire funcionan igual. SMTP y Mailpit siguen en local.
- `appsettings.Demo.json`: en Demo cada log sale una sola vez (Serilog) y sin las consultas SQL de Npgsql, que superaban el límite de logs de Railway.

#### Corregido

- Un webhook de Stripe sin cabecera `Stripe-Signature` respondía 500 en vez de 400 `bad_request` (S4); en Demo el endpoint es público.

#### Cambiado

- Migraciones al arrancar, datos de demo y «Restablecer datos de demo» (H8) funcionan en `Development` y en `Demo`, nunca en `Production`. En Demo la contraseña común de demo sale de `Seed__DemoPassword`, no de la del repositorio.
- La API toma el esquema y el host de las cabeceras `X-Forwarded-*`: detrás del proxy de Railway, las cookies `Secure` y el antiforgery ven la petición como HTTPS.
- Email: la cadena SMTP acepta `Username` y `Password` y usa STARTTLS si el servidor lo ofrece; Mailpit en local sigue igual.
- Documentos: objetivo de la demo también en Railway (`CLAUDE.md`, `docs/prd-overview.md`), entornos (`docs/architecture.md`), seed y reset en Demo (`docs/plan.md`), SMTP, MinIO público y health checks (`docs/integrations.md`).

### Sistema de movimiento

#### Añadido

- Sistema de movimiento (`docs/motion.md`): principios, coreografía por evento, comportamiento responsive, accesibilidad y rendimiento. Tokens en `web/src/app/globals.css`: curvas `ease-out`, `ease-in-out`, `ease-drawer` y un resorte en CSS puro (`ease-spring`, con `linear()`), duraciones por tipo de capa y la clase `motion-fade-only`, que con movimiento reducido deja solo el fundido. Clases compartidas para velos, diálogos, menús y hojas en `web/src/components/ui/motion.ts`.
- Carga con esqueletos, como pide `docs/screens.md`: el área admin muestra la silueta de su barra lateral y su contenido en lugar de un spinner a pantalla completa, y Mis trabajos, Trabajos del pintor, Tablero admin, Pintores, Revisión y Finanzas muestran tarjetas fantasma. Nuevo componente compartido `Skeleton` / `CardListSkeleton`.
- Los botones responden al tocarlos: se hunden un poco y vuelven con un rebote ligero; las paredes del editor de estancia, que antes saltaban sin transición, hacen lo mismo con más profundidad. Con movimiento reducido no escalan. Nueva utilidad CSS `pressable` (`--press-scale`).
- En el móvil, la hoja del editor se cierra arrastrándola hacia abajo desde el asa o el título: por velocidad o si se arrastra más de un cuarto de su altura; si no, vuelve a su sitio. Hacia arriba ofrece resistencia (C2.3).

#### Cambiado

- Los menús ⋯ y «Añadir» del esquema crecen desde su botón con un pequeño rebote y se cierran con animación (antes aparecían desde su centro y desaparecían de golpe). Con movimiento reducido solo se desvanecen (C2.2).
- Los diálogos (confirmar, formularios, renombrar y sesión caducada) entran desde el centro con un pequeño rebote y salen más rápido; mientras se van, el velo ya no bloquea los toques. El visor de fotos del admin aparece con un fundido. Con movimiento reducido solo se desvanecen.
- Los toasts siguen las duraciones de `docs/screens.md`: éxito 3 s, deshacer 5 s y error hasta que el usuario lo cierra, con su botón de cerrar (antes todos se iban a los 4 s).
- Desarrollo: `toast` se importa de `@/lib/toast`; ESLint impide importarlo directamente de `sonner`.

#### Corregido

- La hoja del editor de estancia (móvil y tableta) ya no desaparece de golpe al cerrarse con Guardar, Cancelar, la X, Escape o el velo: se ve su animación de salida, y al reabrir una estancia vuelve a partir de lo guardado (C2.3).
- La hoja del editor entra y sale por un solo eje: desde abajo en el móvil y desde la derecha en tableta (antes, entre 768 y 1023 px, se movía en diagonal). Usa la curva de cajón del sistema (380 ms al entrar, 240 ms al salir), con movimiento reducido solo se desvanece, y mientras se cierra el velo ya no se come los toques.
- Al elegir «Renomear» en el menú ⋯ de una estancia, el foco se queda en el campo del diálogo; la salida animada del menú lo devolvía al botón ⋯ (C2.2).

## H8b · Pulido para la demo: PWA, escritorio, accesibilidad y ensayos — 2026-10-26, [PR #12](https://github.com/nilh77/pinta/pull/12)

### Añadido

- PWA instalable: manifiesto con la paleta B, iconos generados (`tools/pwa_icons.py`) y un service worker propio, solo en el build de producción, que guarda los estáticos, los iconos y las páginas visitadas para abrir sin conexión y nunca `/api`. En la pantalla 8, invitación a instalar: botón donde el navegador lo ofrece y la indicación «Compartir › Añadir a pantalla de inicio» en iOS.
- Estados globales: banda «Sin conexión», diálogo «Tu sesión ha caducado» que vuelve a la misma página tras entrar (el borrador local se conserva), páginas 404 y de error traducidas y aviso de cookies técnicas.
- Pantalla 0: comprobador de cobertura por código postal (C1.1, C4.1) con la lista de espera si aún no llegamos, la misma que en la pantalla 6.
- Escritorio D3: el detalle del trabajo en dos columnas a partir de 1024 px (estado e historial a la izquierda, desglose y pagos a la derecha); en el móvil, mismo orden que antes.
- `docs/demo-checklist.md`: preparación de la demo, el guion paso a paso con lo que hay que comprobar y el plan B.

### Cambiado

- PT-2026-0106 pasa a Rui, en Oeiras, para que una sola pestaña de pintor cubra la parte P1–P2 del guion.
- El guion pide la dirección de la solicitud en una zona de Rui, confirmar el email desde Mailpit y una dirección por rol en el navegador (`docs/plan.md`).
- Documentos: decisiones de H8b en `docs/plan.md`; PWA, sesión caducada y pantalla 0 sin «desde X €/m²» (el cliente nunca recibe tarifas) en `docs/screens.md`.
- Accesibilidad (revisión con axe en todas las pantallas y con teclado): los grupos de opciones (pantalla 1, talla y pintura) y las pestañas (mis trabajos, pintor, cuenta, trabajo del admin) se manejan con las flechas; el selector de idioma se nombra empezando por el código visible; el trabajo del admin tiene su `h1` y cada pestaña su `h2`; listas de definición corregidas; los campos de archivo ocultos tras su botón.

### Corregido

- Sesiones: la cookie de sesión había perdido la comprobación del sello de seguridad, así que un pintor desactivado (A4.2), un cliente anonimizado (C5.8) o una cuenta borrada al restablecer la demo seguían con la sesión abierta. Ahora se cierra en un minuto como máximo. En el ensayo, una foto subida con la sesión de una cuenta borrada no llegaba al trabajo.
- En las tarjetas estrechas del esquema, la marca de «descrita» tapaba el nombre cuando aparecía «Humedad».
- El pintor veía «Sintra, Sintra» u «Oeiras · Oeiras»: el municipio solo aparece si es distinto de la localidad.

### Verificado

- Lighthouse móvil en la pantalla 2 (con un borrador): 100 de rendimiento y 100 de accesibilidad en tres pasadas (LCP 0,9–1,5 s, CLS ≈ 0), en local con la simulación de móvil de Lighthouse.
- Guion de la demo: tres ensayos completos en el navegador tras restablecer, con cliente a 390 px en `127.0.0.1`, admin a 1440 px en `localhost` y pintor en `[::1]`, pago MB WAY real de Stripe en modo test y emails en Mailpit. El primero encontró lo corregido arriba; el segundo y el tercero, seguidos y tras restablecer, sin errores de la aplicación (criterio de salida de H8). Finanzas del mes anterior igual al cálculo a mano en los tres.

## H8a · Pulido para la demo: datos y pintor — 2026-10-26, [PR #11](https://github.com/nilh77/pinta/pull/11)

### Añadido

- Datos de demo con un trabajo en cada estado relevante, construidos con los servicios reales (precios del motor, pagos, asignaciones y pagos a pintores) y fechas relativas a hoy: PT-…-0101 y 0102 en revisión (0102 con el semáforo ámbar), 0103 con visita técnica de Rui (Premium), 0104 con precio confirmado, 0105 con la señal pagada por MB WAY, 0106 programado hoy para Carla con un extra de catálogo, 0107 en curso con fotos de avance, 0108 terminado con fotos del resultado, 0094 caducado y 0095 rechazado. Las fotos son ilustraciones generadas (`tools/demo_images.py`) que se suben a MinIO.
- Admin › Ajustes › «Restablecer datos de demo» (`POST /api/admin/demo/reset`, solo en Development, con confirmación): vacía los módulos y los ficheros, conserva a los dos socios (el admin sigue con la sesión iniciada) y vuelve a sembrar la demo con fechas relativas a hoy.
- P2 · Fotos de avance: con el trabajo en curso, el pintor envía fotos de avance y el cliente las ve en la pantalla 10.
- P2 · «Reportar incidencia» (programado o en curso): texto y fotos opcionales; los socios reciben un email y la ven en el detalle del trabajo en admin. El cliente no la ve.

### Cambiado

- Documentos: reparto de H8 en dos PR y decisiones en `docs/plan.md`; las rutas son las mismas en los tres idiomas, fotos de avance, incidencias y el reinicio de la demo en `docs/screens.md`; contextos `progress` e `incident`, `/progress`, `/incidents` y `/api/admin/demo/reset` en `docs/api.md`.

### Corregido

- Un cuerpo JSON que no se puede leer (mal formado o con un valor de enumeración desconocido, p. ej. `"occupancy": "abandoned"`) responde 400 `bad_request` como ProblemDetails en lugar de 500, y ya no se registra como error del servidor. El frontend tiene texto para `bad_request` en los tres idiomas.
- Al ejecutar la supresión de una cuenta (C5.8), el registro de emails enviados ya no conserva la dirección ni el contenido de los emails del cliente.
- Tests: el test de reembolso automático (S4) fallaba a veces en CI porque esperaba 10 s a Hangfire, que revisa su cola cada 15 s; ahora espera hasta 30 s.

### Verificado

- En el navegador sobre un stack nuevo: el reinicio desde Ajustes deja los 13 trabajos de demo en sus estados; a 390 px Rui ve sus trabajos, añade una foto de avance a 0107 y reporta una incidencia; Miguel ve las 3 fotos de avance y nada de la incidencia; a 1440 px el admin ve la incidencia (pt, es, en) y los dos socios reciben el email. El mes cerrado de H7 sigue igual al cálculo a mano.

## H7 · Finanzas y área del cliente — 2026-10-23, [PR #9](https://github.com/nilh77/pinta/pull/9)

### Añadido

- Admin › Finanzas (`/admin/finanzas`): por mes, ingresos sin IVA (trabajos cerrados y señales retenidas de cancelaciones), IVA, material, pintores (el importe real del pago al pintor), margen bruto y %, costes por categoría, beneficio y la mitad de cada socio; los trabajos del mes; costes de operación con las 5 categorías del acuerdo de socios; pagos a pintores pendientes con «Marcar como pagado» (fecha y referencia; el pintor lo ve en «Mis pagos»); «Cerrar mes» para un mes ya terminado, que congela sus cifras; exportación CSV (A5.1–A5.4).
- Un mes cerrado no admite cambios de costes (`period_closed`); cerrar dos veces o el mes en curso se rechaza. Marcar pagos sigue permitido porque es caja.
- Pantalla 12 · Cuenta (`/cuenta`): nombre, email (cambiarlo pide confirmarlo de nuevo), teléfono, idioma (la web y los emails cambian a él), NIF y empresa por defecto, avisos, contraseña, cerrar sesión y pedir la supresión de la cuenta (C5.8). Enlace «Conta» en la cabecera.
- Supresión de cuenta: el cliente la pide, los socios reciben un email y la ejecutan en Admin › Ajustes (`/admin/ajustes`), viendo qué pasa con cada trabajo. Los trabajos cancelables se cancelan con la política de reembolso; todos pierden la dirección, notas, NIF y fotos del cliente (código, importes e historial se conservan); la cuenta queda anónima y sin acceso. Un trabajo en curso o con el resto pendiente la bloquea.
- Pantalla 9: «Empieza el …» en los trabajos programados y «Pagar el resto» en los terminados.
- Recordatorios (S3): a las 09:00, al cliente 3 días antes de que caduque su precio (una vez) y a los admins las solicitudes con el plazo de revisión vencido; los lunes, a los admins los documentos de pintores que caducan en 30 días.
- Datos de demo: Ana, Miguel y Lisboa Rent, y el mes anterior con PT-…-0091 (TC08) y PT-…-0092 (TC05) cerrados por Rui y pagados, PT-…-0093 (TC03) cancelado 3 días antes, costes (alojamiento, dominio y comisiones de Stripe estimadas) y el mes cerrado. Las solicitudes nuevas se numeran desde la 0121.

### Cambiado

- Documentos: decisiones de H7 en `docs/plan.md` con la tabla del cálculo a mano del mes de demo; categorías de coste y cifras del mes en `docs/data-model.md`; endpoints de finanzas, cuenta y supresión en `docs/api.md`; pantallas 10, 12, Finanzas y Ajustes en `docs/screens.md`; C5.8 en `docs/functional-requirements.md`. Las valoraciones del cliente quedan fuera del MVP, como dice `docs/prd-overview.md`.
- `GET /api/jobs` incluye `scheduledOn`, y un trabajo terminado cuenta como pendiente de acción del cliente.

### Corregido

- En la cabecera del cliente, «Sair» se salía de la pantalla a 390 px: en el móvil el cliente cierra sesión desde «Conta».

### Verificado

- Criterio de salida: el mes anterior sembrado cierra con 1.647,43 € de ingresos, 499,27 € de margen, 63,93 € de costes, 435,34 € de beneficio y 217,67 € por socio, igual que el cálculo a mano de `docs/plan.md` (también en un test); un mes cerrado rechaza costes.
- En el navegador a 390 y 1440 px (pt; Ajustes y la cuenta también en es), con un trabajo de este mes cerrado con webhooks reales de Stripe en modo test: Finanzas de septiembre igual a la tabla; en octubre, un coste nuevo cambia el beneficio al momento, «Cerrar mes» no aparece y el pago de Carla se marca como pagado y ella lo ve pagado; los dos CSV con los totales correctos; Ana cambia el idioma de su cuenta (la página pasa a `/es` y vuelve), pide la supresión, los dos socios reciben el email y al anonimizarla ya no puede entrar y su trabajo cancelado conserva código e importes sin datos personales.

### Pendiente

- Un JSON mal formado (por ejemplo, una categoría que no existe) responde 500 en vez de 400 en toda la API.
- El registro de emails enviados conserva la dirección de un cliente anonimizado.

## H6b · Visita técnica del pintor y pagos al pintor — 2026-10-23, [PR #8](https://github.com/nilh77/pinta/pull/8)

### Añadido

- Visita técnica hecha por un pintor: «Pedir visita» ofrece los socios y los pintores activos que cubren el concelho; el pintor recibe un email sin el precio de la visita y la ve en «Próximos» con la etiqueta «Visita» (A2.6).
- P3 · `/pintor/visitas/{id}`: lo que indicó el cliente, las medidas reales corregidas con el editor de estancia del constructor (añadir o quitar estancias), trabajos extra con el pago al pintor, fotos directas a almacenamiento y una nota. El informe sin enviar se guarda en el móvil. Al enviarlo, el trabajo vuelve a «En revisión» con nuevo plazo, sus medidas pasan a ser el borrador `site_visit` y los admins reciben un email (P3.1).
- Admin: panel «Informe de la visita» con la nota y las fotos; las partidas libres propuestas en la visita llegan con el pago al pintor y el precio al cliente «por fijar», y confirmar el precio se bloquea (422 `extras`) hasta ponerlo.
- Pagos al pintor: al cerrarse un trabajo con el pago del resto se crea un pago pendiente por el importe de la oferta aceptada, uno por trabajo aunque el webhook se repita (`finance.painter_payouts`). `GET /api/painter/payouts` y `GET /api/admin/payouts` (solo lectura) (A5.4, primera mitad).
- P4 · `/pintor/pagos`: lo pendiente, lo pagado en el mes elegido, la lista por trabajo y el IBAN enmascarado, que se cambia con la contraseña (P4.1). Submenú Trabajos / Pagos en la zona del pintor.
- Ficha del pintor en el admin: sección «Pagos al pintor» de solo lectura.
- Test de contrato ampliado: `/api/painter/visits/{id}` no lleva ningún importe y `/api/painter/payouts` no lleva precio al cliente ni margen.

### Cambiado

- Documentos: decisiones de H6b en `docs/plan.md`, P3, P4 y A2 en `docs/screens.md`, rutas y cuerpos en `docs/api.md`, informe de visita y pago al pintor en `docs/data-model.md`, y la transición del pintor en `docs/states.md`.
- Las fotos de resultado (P2) y de visita (P3) usan el mismo selector de fotos.

### Corregido

- La caducidad diaria de precios ya no se detiene entera si un trabajo cambia mientras corre (por ejemplo, llega la señal): ese trabajo se deja y sigue con los demás (S3). Su test ya no adelanta el reloj sobre la base de datos compartida, lo que podía caducar precios de otros tests.

### Verificado

- En el navegador a 390 y 1440 px (todo en pt; «Mis pagos» también en en y la ficha del admin en es), con Stripe en modo test: el admin pide la visita de TC01 a Carla; Carla corrige el largo a 5 m, propone «Reparar fissura» por 40 € con 2 fotos y una nota (el borrador sobrevive a recargar la página) y envía; el admin ve el informe, no puede confirmar hasta poner 90 € al extra y confirma la versión 2. Tras la señal, la oferta, el trabajo y el resto pagados con webhooks reales, Carla ve 289,20 € pendientes en «Mis pagos» y el admin los ve en su ficha.

### Pendiente

- Marcar los pagos al pintor como pagados con referencia y la pantalla de Finanzas: H7 (A5.4).
- P3 propone solo partidas libres: el catálogo de partidas extra no es público; la API ya acepta `catalogKey`.

## H6a · Pintores: alta, asignación y ejecución — 2026-10-23, [PR #7](https://github.com/nilh77/pinta/pull/7)

### Añadido

- Admin › Pintores: lista con estado (invitado, activo, inactivo), zonas, trabajos hechos y valoración; alta con nombre, email e idioma y, si se quiere, teléfono, NIF, especialidades, concelhos, IBAN y notas, que envía la invitación (válida 72 h). Ficha para editar los datos (IBAN cifrado y siempre enmascarado, valoración interna), reenviar la invitación, activar o desactivar (un pintor desactivado no puede entrar ni recibir ofertas), documentos con caducidad y sus trabajos (A4.1–A4.4).
- `/pintor/alta`: el pintor elige la contraseña desde el enlace del email y confirma o completa la ficha que preparó el admin (teléfono, NIF, concelhos e IBAN); un enlace caducado pide una nueva invitación (A4.2).
- Asignación: pestaña «Asignación» del trabajo con los pintores activos que cubren el concelho, fecha de inicio y el historial de ofertas y respuestas; una oferta nueva retira la anterior. El pintor acepta (el trabajo pasa a «Programado» con esa fecha y el cliente recibe el email) o rechaza con motivo (aviso al admin); una oferta ya respondida o retirada da `assignment_taken`; sin respuesta en 48 h se avisa una vez a los admins (A3.2, P1.1, P1.2).
- P1 · `/pintor`: pestañas Ofertas, Próximos, En curso y Hechos; tras entrar, el pintor llega aquí.
- P2 · `/pintor/trabajos/{id}`: dirección con enlace al mapa, cliente con botón de llamar (según la configuración), qué pintar con medidas y litros, material por pintura, partidas extra con su pago y lo que cobra; «Empezar trabajo» desde el día programado; fotos del resultado directas a almacenamiento y «Marcar como terminado» con al menos 3; después queda en solo lectura (P1.3, P2.1, P2.2).
- Cliente: en la pantalla 10 ve el nombre del pintor con el sello de verificado al programarse y las fotos del resultado al terminar, con el email para pagar el resto (C5.4, C5.5).
- Test de contrato: ninguna respuesta de `/api/painter/*` lleva precio al cliente, IVA, señal, resto, tarifas ni margen.
- Datos de demo: Rui y Carla activos con zonas y valoración, João invitado.
- Emails: invitación del pintor, oferta nueva, oferta rechazada y sin respuesta (admins), trabajo programado y trabajo terminado (cliente).

### Cambiado

- Documentos: H6 en dos PR, al menos 3 fotos para terminar (P2.2), alta preparada por el admin, invitación de 72 h y el pintor que acepta como actor de «Señal pagada → Programado» en `docs/plan.md`, `docs/functional-requirements.md`, `docs/screens.md`, `docs/states.md`, `docs/api.md` y `docs/data-model.md`.

### Verificado

- En el navegador a 390 y 1440 px y en pt, es y en, con la señal de TC01 pagada en Stripe modo test: el admin invita a un pintor, el pintor se da de alta con el enlace de Mailpit, el admin le ofrece el trabajo, el pintor lo acepta, lo empieza el día programado, sube 3 fotos y lo termina; el cliente ve las fotos y el botón para pagar el resto.

### Pendiente

- H6b: informe de la visita técnica del pintor (P3.1), pagos al pintor pendientes al cerrar el trabajo y pantalla P4 «Mis pagos».
- H8: fotos de avance y «reportar incidencia» en P2.

## H5 · Pagos — 2026-10-23, [PR #6](https://github.com/nilh77/pinta/pull/6)

### Añadido

- Pantalla 11 · Pago (`/mis-trabajos/{id}/pagar?tipo=deposit|balance|site_visit`): Payment Element de Stripe con tarjeta, MB WAY y Multibanco según el importe (aviso del límite diario de MB WAY por encima de 1.000 €, sin MB WAY por encima de 5.000 €), cuenta atrás de 5 minutos para aceptar en la app MB WAY, referencia Multibanco con botones de copiar, «Confirmando el pago…» hasta el webhook y reintento tras un fallo. Volver atrás reutiliza el mismo pago (C5.3).
- `POST /api/jobs/{id}/payments` con el importe calculado en el servidor e `Idempotency-Key`; `GET` de pagos para el cliente y el admin; códigos `quote_expired`, `payment_already_made` y `payment_provider_error` (C5.3).
- Webhook de Stripe con firma verificada y eventos guardados por su id: repetirlo no repite nada. Un pago confirmado lleva el trabajo de «Precio confirmado» a «Señal pagada» o de «Finalizado» a «Cerrado»; un pago que llega para un trabajo cancelado o expirado se devuelve entero y se avisa al admin; disputas por email (S4).
- Reembolsos al cancelar según la política: toda la señal sin fecha o a 7 días o más del inicio, la mitad después; el admin puede devolver todo como excepción. Se envían a Stripe con Hangfire y el cliente recibe el email (C5.6, A3.4).
- Fecha de inicio: el admin la fija al pasar a «Programado» y se ve en el detalle del cliente y en el tablero (A3.3).
- Visita técnica de pago: el cliente la paga antes de la visita y, si es descontable, se resta del subtotal de la cotización siguiente; caso dorado TC15 (A2.6).
- Recibos PDF simulados por cada pago («Documento simulado, sin validez fiscal») en el idioma del cliente, con los datos de la empresa, nuevos en Precios › Reglas (C5.3, A1.6).
- Pantalla 10: pagar señal, visita y resto, estado de cada pago, reembolsos y recibos. Admin: pestaña Pagos.
- Emails de pago recibido (con la nota de «Stripe» en el extracto de MB WAY), referencia Multibanco, reembolso, devolución automática y disputa.

### Cambiado

- Documentos: decisiones de H5 en `docs/plan.md` (historias C5.3, C5.5, C5.6, A3.4 y S4), fórmula del descuento de la visita en `docs/pricing-engine.md`, nuevos endpoints y campos en `docs/api.md` y `docs/data-model.md`.

### Corregido

- El AppHost arranca el Stripe CLI con `--events`: las versiones recientes del CLI no reenvían nada sin esa lista.

### Verificado

- Con Stripe en modo test y el CLI: la señal de TC01 (147,68 €) pagada con la tarjeta 4242… pasa el trabajo a «Señal pagada» solo al llegar el webhook; reenviar el evento con `stripe events resend` no duplica ni la transición ni el email; cancelar 3 días antes del inicio reembolsa 73,84 € (50%) en Stripe y el pago queda «reembolsado en parte».

### Pendiente

- El pago del resto solo se puede probar con tests hasta que los pintores marquen «Finalizado» en H6.

## H4 · Revisión y máquina de estados — 2026-10-23, [PR #5](https://github.com/nilh77/pinta/pull/5)

### Añadido

- Admin · Revisión: cola «En revisión» de la más antigua a la más reciente con semáforo del plazo (verde, ámbar con menos de 24 h laborables, rojo vencido) y los «Pendiente de email» aparte; detalle con cliente, dirección, fechas, descripción y fotos a pantalla completa (A2.1, A2.2).
- Borrador de revisión que se recalcula en el servidor al editar: estancias y medidas, pintura, ocupación, añadir estancias, partidas extra del catálogo o libres, Premium a mano y subtotal fijado a mano con motivo obligatorio. Desglose interno con material, mano de obra, pago al pintor y margen con aviso por debajo del 20% (A2.3–A2.5, A2.7).
- Confirmar precio con nota para el cliente; con margen bajo pide confirmarlo expresamente. Válido 15 días; el cliente recibe el email (A2.8). Rechazar con motivo (A2.9). Visita técnica con un socio, fecha, hora y precio, y vuelta a revisión al terminarla (A2.6).
- Admin · Trabajos: lista paginada o tablero por estado, filtros por estado, fechas, concelho y Premium, búsqueda por código, nombre o email, exportación CSV; ficha con pestañas Cotización, Versiones, Archivos e Historial (estados con quién, cuándo y motivo, y emails enviados). Cambio de estado manual solo entre transiciones permitidas y cancelación con motivo (A3.1, A3.3–A3.5).
- Admin · Cobertura: prefijos postales por concelho con interruptor, alta de prefijos y lista de espera con exportación CSV (A1.7).
- Cliente · Mis trabajos (pantalla 9): activos e historial con estado, progreso y «Revisar y aceptar» destacado (C5.1).
- Cliente · Detalle del trabajo (pantalla 10): contenido por estado; con precio confirmado, una línea «Pintura de N elementos · m²» y una por partida extra con IVA, total, señal, resto, nota del revisor y validez con cuenta atrás. «Tengo dudas» (mensaje a los socios por email), rechazar el precio, cancelar con el reembolso calculado y pedir nuevo precio si expiró (C5.2, C5.6, C5.7).
- Caducidad diaria a las 03:00 de Lisboa: un precio confirmado el día D vale hasta D+15 y el día D+16 pasa a «Expirado» con email al cliente (S3).
- Recuperar contraseña: `/recuperar` y `/restablecer`, enlace válido 2 horas, misma respuesta exista o no el email (S1).
- Emails con registro y reintentos (hasta 5) en `notifications.outbox`; nuevos emails de precio confirmado, rechazo, caducidad, visita técnica, dudas y rechazo del cliente a los socios, y recuperación de contraseña (S2).
- URLs firmadas de lectura para fotos y vídeos, solo para admins y el cliente del trabajo (C5.5).
- Caso dorado TC14 (TC10 con subtotal fijado a mano) en el motor de precios.
- Enlace «Mis trabajos» o «Panel» en la cabecera y «Ver mi trabajo» en la confirmación.

### Cambiado

- Documentos: pagos (C5.3) y reembolsos pasan a H5, asignación de pintores a H6; en H4 la visita técnica la hace un socio. La pantalla 10 ofrece «Tengo dudas» en lugar de «Pedir cambios». Nuevos endpoints en `docs/api.md`: socios, exportación CSV y fin de visita.
- Toda transición pasa por la máquina de estados: las no permitidas devuelven `409 invalid_transition`; editar con una versión antigua del trabajo, `409 concurrency_conflict`.

### Corregido

- Cerrar sesión en el panel o en el área del cliente lleva al inicio en lugar de a «Entrar».

### Pendiente

- «Aceptar y pagar» muestra «Pago disponible en breve» hasta H5; la cancelación aún no envía email ni reembolsa porque no hay pagos.

## H3 · Envío de la solicitud — 2026-10-22, [PR #4](https://github.com/nilh77/pinta/pull/4)

### Añadido

- Pantalla 5 · Fotos y detalles: fotos y vídeos por estancia y generales, subida directa al almacenamiento con progreso, reintento y quitar; compresión a unos 2 MP en el dispositivo; descripción de hasta 2.000 caracteres (C3.1, C3.2).
- Pantalla 6 · Dirección y fecha: comprobación del código postal con su concelho, lista de espera fuera de cobertura, «Lo antes posible» o un rango de fechas a partir de 3 días laborables y de hasta 60 días (C4.1, C4.2).
- Pantalla 7 · Cuenta: crear cuenta o entrar dentro del flujo, login con Google si está configurado, factura a empresa con NIF validado (C4.3).
- Pantalla 8 · Confirmación con el código `PT-AAAA-NNNN`, próximos pasos, resumen y reenvío del email de confirmación (C4.4, C4.5).
- `POST /api/jobs` idempotente con `Idempotency-Key`: crea el trabajo, la versión de cotización «estimación» con la copia de precios y une las fotos del borrador. Queda «Pendiente de email» hasta confirmar el email y entonces pasa a «En revisión» con el plazo de revisión (C4.4, C4.5).
- Un solo email «Hemos recibido tu solicitud» en el idioma del cliente, con el enlace de confirmación cuando hace falta.
- Máquina de estados del trabajo con la tabla completa de `docs/states.md` e historial de cambios.
- Subidas firmadas a S3/MinIO con límites de tipo, tamaño y número; limpieza diaria de subidas sin confirmar.
- `GET /api/coverage/check`, `POST /api/coverage/waitlist` y el ajuste «antelación mínima de las fechas» en A1.

### Cambiado

- Documentos: descripción de 2.000 caracteres, comprobación de cobertura por `GET`, días laborables de lunes a viernes, un solo email al enviar y nuevo formato de `POST /api/jobs` con `draftId`.

### Pendiente

- La pantalla de admin de Cobertura llega en H4.
- «Ver mi trabajo» desde la confirmación llega con el área del cliente.
- Las cuentas creadas con Google no piden teléfono todavía.

## H2 · Constructor del cliente — 2026-10-22, [PR #3](https://github.com/nilh77/pinta/pull/3)

### Añadido

- Landing del board Inicio (y escritorio D1) con «Cotizar gratis»; el idioma elegido se recuerda en el dispositivo y la primera visita es siempre en portugués (C1.1).
- Paso 1 · Tipo de trabajo: pared o techo, habitación o vivienda completa; aviso de cotización a medias y confirmación antes de descartar estancias (C2.1).
- `RoomEditor`: vista cenital con paredes A–D y techo que se tocan, tallas S/M/L o medidas exactas, pintura sugerida, daños y m² al instante (C2.2, C2.3, C2.5, C2.6).
- Paso 2 · Esquema: ocupación, estancias con área y estado, renombrar, duplicar, eliminar con deshacer, máximo de 30 elementos y estimación provisional en vivo; editor en hoja inferior en móvil y constructor en tres columnas desde 1024 px (C2.4).
- Paso 4 · Estimación con rango con IVA, área, insignias, aviso de daños y resumen por estancia; sin tarifas, material ni margen (C2.8).
- Borrador en el dispositivo que sobrevive a recargas y caduca a los 30 días (C2.7).
- Cálculo de área en el navegador con las mismas reglas de redondeo que `Pinta.Pricing`, probado con los casos dorados.
- `GET /api/catalog` incluye el plazo de revisión y la validez del precio (solo días).

### Cambiado

- La vivienda completa empieza con sala, cocina, baño y dormitorio sin describir; la ocupación se elige en el esquema (documentos 6.2 y 6.4 actualizados).

### Pendiente

- El botón «Continuar para precio final» queda desactivado hasta H3 (fotos y envío).
- La landing aún no tiene el comprobador de cobertura ni el desde-precio (H3, C4.1).

## H1 · Precios y catálogo — 2026-10-22, [PR #2](https://github.com/nilh77/pinta/pull/2)

### Añadido

- Motor de precios `Pinta.Pricing`: librería pura que reproduce `docs/reference/pricing_reference.py` al céntimo, con validación de entradas y política de reembolso. Casos dorados TC01–TC13 como tests.
- Módulo Catalog con pinturas, tipos de superficie, tipos de estancia (tallas S/M/L y pintura sugerida), modificadores de ocupación, partidas extra, configuración global y zonas de cobertura. Semilla con la configuración del documento 6.3 y los 16 concelhos del distrito de Lisboa.
- `GET /api/catalog`: opciones del constructor en el idioma de la petición, sin tarifas.
- CRUD del admin en `/api/admin/catalog/*`, `/api/admin/settings` y `/api/admin/coverage`, con versión y `409 concurrency_conflict`; sin borrado (A1.1–A1.7).
- `POST /api/quotes/estimate`: área, rango y marcas para el cliente, con límite de 60 por minuto por IP (C2.8).
- `POST /api/admin/quotes/simulate`: desglose completo en céntimos, sin guardar nada (A1.8).
- Pantalla A1 `/{locale}/admin/precios` con pestañas editables, guardado conjunto, aviso de conflicto y de cambios sin guardar, y simulador lateral. Textos en pt, es y en.
- Tests de arquitectura que prohíben I/O, reloj, aleatoriedad y coma flotante en `Pinta.Pricing`.
- Este `CHANGELOG.md`.

### Cambiado

- La API solo acepta números JSON (no cadenas), así el cliente TypeScript los tipa como `number`.
- Glosario: tabla `catalog.modifiers` y claves de catálogo (`paintId: "matte"`) en las peticiones de cotización.

### Pendiente de revisar

- Los prefijos postales de la semilla de cobertura son aproximados.
- «Descuento de huecos» de la pantalla A1 queda fuera hasta que el documento 6.3 defina la regla.

## H0 · Cimientos — 2026-10-22, [PR #1](https://github.com/nilh77/pinta/pull/1)

### Añadido

- PRD en `docs/`, `CLAUDE.md` y `README.md` con requisitos, arranque, credenciales de demo y tests.
- Solución .NET 10 con los nueve módulos, un DbContext y un esquema por módulo, `Pinta.SharedKernel` y `Pinta.Pricing` vacía.
- API con Identity (cookie; roles client, painter y admin), registro, login, confirmación de email, ProblemDetails con `code` estable, antiforgery con `X-XSRF-TOKEN`, límites de peticiones y Hangfire.
- Orquestación local con Aspire: PostgreSQL, MinIO, Mailpit, API y web.
- Web Next.js con next-intl (pt, es, en), paleta B, cliente de API tipado y páginas de acceso.
- Tests de arquitectura, de integración con Testcontainers y Vitest; CI en cada push a `main` y en los PR.

### Cambiado

- Contraseña mínima de 10 caracteres (C4.3).
- Importes en PT y ES con el formato `1.270,00 €`.
