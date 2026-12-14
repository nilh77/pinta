# Pinta — Fase 6.4: PRD · Pantallas

> Fuente: documento 6.4 del PRD de Pinta (https://claude.ai/artifact/KMqXsZTTvgDWKeqEQW7sBJ). Si este archivo y el documento difieren, manda el documento.

## Cómo leer este documento

Cada pantalla se describe con la misma ficha, para que Claude Code pueda implementarla sin interpretar el diseño:

- **Ruta y board**: la URL en Next.js (siempre bajo `/{locale}`) y el board del [canvas de diseño](https://claude.ai/artifact/QXmJ1wZgXMpmRUHx6pHXKz) que la dibuja.
- **Datos**: qué muestra y de qué endpoint del documento 6.5 lo obtiene.
- **Acciones**: qué puede hacer el usuario y a qué endpoint llama.
- **Validaciones**: reglas en cliente (Zod), que el servidor repite siempre.
- **Estados**: vacío, carga y error. Las historias de usuario que cubre (documento 6.2) van entre corchetes.

Reglas comunes a todas las pantallas:

- Mobile-first a 390 px; el escritorio se describe en la última sección.
- Carga: esqueletos con la forma del contenido, nunca un spinner a pantalla completa. Si una petición tarda más de 10 s, se muestra «Está tardando más de lo normal» con botón de reintentar.
- Error: se traduce el `code` de ProblemDetails; los errores por campo van bajo cada campo y el foco salta al primero.
- Los botones principales se desactivan mientras se envía y muestran un indicador dentro del botón.
- El borrador del constructor se guarda en `localStorage` (con try/catch) para no perder trabajo al recargar; al iniciar sesión o enviar, se limpia.
- Textos con next-intl en pt, es y en; importes con `Intl.NumberFormat('pt-PT', {style:'currency', currency:'EUR'})` adaptado al idioma; fechas en hora de Lisboa.
- Accesibilidad: objetivos táctiles de 44 px, contraste AA, etiquetas en todos los campos, el esquema tiene equivalente en lista para lectores de pantalla.

## Cliente · cotización

### 0 · Inicio

- **Ruta y board**: `/{locale}` · Inicio.dc.html. Pública, sin sesión. \[C1.1\]
- **Datos**: textos estáticos traducidos; comprobador de cobertura. Sin «desde X €/m²»: el cliente nunca recibe tarifas (decisión de H8).
- **Acciones**: «Calcular mi precio» → pantalla 1. Código postal → `GET /api/coverage/check?postalCode=`; si está fuera, formulario de lista de espera (`POST /api/coverage/waitlist`). Selector de idioma en la cabecera. «Entrar» para clientes con cuenta.
- **Validaciones**: código postal `^\d{4}-\d{3}$`.
- **Estados**: cobertura: «Sí llegamos a {localidad}» o «Aún no llegamos» con la lista de espera; si la comprobación falla, un aviso para reintentar.
- **Alcance por hitos**: H2 construye la landing sin el comprobador de cobertura, que llega en H8 (en H3 solo se hizo en la pantalla 6). La comprobación es `GET /api/coverage/check?postalCode=` (docs/api.md).

### 1 · Tipo de trabajo

- **Ruta y board**: `/{locale}/cotizar` · Tipo.dc.html. \[C2.1\]
- **Datos**: tres opciones, como el board: una pared o un techo (superficie suelta), una habitación y una vivienda completa.
- **Acciones**: elegir tipo → pantalla 2. Vivienda completa precarga sala, cocina, baño y un dormitorio en talla M, sin describir. Superficie y habitación empiezan con un elemento y abren su editor.
- **Validaciones**: hay que elegir un tipo para continuar. La ocupación se elige en la pantalla 2.
- **Estados**: si hay borrador guardado, aviso «Tienes una cotización a medias» con «Continuar» y «Empezar de nuevo».

### 2 · Esquema de la vivienda

- **Ruta y board**: `/{locale}/cotizar/esquema` · Main.dc.html. Es la pieza diferencial del producto. \[C2.2, C2.3\]
- **Datos**: ocupación (vacía, con muebles, habitada) con una línea que explica por qué cambia el precio; sin valor por defecto en habitación y vivienda (la estimación en vivo usa vacía hasta elegirla y «Ver mi precio» la pide); en superficie suelta, vacía por defecto. Tarjetas de estancia y superficie dispuestas como un esquema simple (no un plano a escala). Cada tarjeta muestra el nombre, las medidas o la talla, el m² y un punto de color con la pintura. Pie fijo con m² totales y rango estimado en vivo (`POST /api/quotes/estimate` con debounce de 400 ms).
- **Acciones**: añadir estancia (tipo de la lista) o superficie; tocar una tarjeta → pantalla 3; duplicar; eliminar con deshacer (toast 5 s); renombrar. «Ver estimación» → pantalla 4.
- **Validaciones**: de 1 a 30 elementos; no se avanza con elementos de área 0 (se marcan en rojo).
- **Estados**: vacío con ilustración y «Añade tu primera estancia». Si la estimación falla, el pie muestra «No pudimos calcular» con reintentar, y el esquema sigue editable.

### 3 · Editor de estancia

- **Ruta y board**: hoja inferior sobre la pantalla 2, con URL `?el={index}` · Estancia.dc.html. \[C2.4–C2.7\]
- **Datos**: vista cenital de la estancia con las paredes A, B, C y D y el techo, que se seleccionan tocando. Medidas: modo «Sé las medidas» (largo, ancho y alto, por defecto 2,60) o «No sé» (tallas S, M y L con su equivalencia en metros). Pintura con sugerencia según el tipo de estancia (baño → anti-humedad). Interruptor «Hay humedades, grietas o desconchones». Para superficies sueltas: tipo, largo y alto.
- **Acciones**: alternar paredes y techo; cambiar medidas y talla; elegir pintura; guardar (cierra la hoja) o cancelar.
- **Validaciones**: largo y ancho de 0,50 a 30 m; alto de 2 a 6 m; superficie suelta hasta 40 × 20 m; al menos una pared o el techo. Coma decimal aceptada en pt y es.
- **Estados**: el m² de la estancia se recalcula en el cliente al instante con la misma fórmula que el motor (solo área, nunca precio).

### 4 · Estimación

- **Ruta y board**: `/{locale}/cotizar/estimacion` · Estimacion.dc.html. \[C2.8\]
- **Datos**: rango «entre X € y Y € IVA incluido» y, debajo, más pequeño, el mismo rango sin IVA (ver «Precios con y sin IVA» en Estados globales), m² totales, lista de elementos con su m², qué incluye (material, mano de obra, protección y limpieza) y qué sigue (revisión humana en 2 días laborables y precio cerrado válido 15 días). Insignias: «Mínimo aplicado», «Trabajo Premium» y «Rango amplio por tallas o daños».
- **Acciones**: «Añadir fotos y enviar» → pantalla 5 (en H2 se muestra desactivado con «Disponible en breve»; se activa en H3); «Editar» → pantalla 2.
- **Validaciones**: si `overMax`, no hay rango: se muestra «Este trabajo necesita un presupuesto a medida» y se puede enviar igualmente.
- **Estados**: el rango nunca se muestra desactualizado; durante el recálculo aparece atenuado.

### Pie y páginas legales (no dibujado)

- **Pie**: en Inicio y en las páginas legales. Enlaces a Termos, Privacidade y Cookies; datos de la empresa (nombre, NIF y morada, de `GET /api/company`, los de Admin › Precios › Empresa) y el enlace obligatorio al **Livro de Reclamações** electrónico (`https://www.livroreclamacoes.pt`).
- **Rutas**: `/{locale}/termos`, `/{locale}/privacidade` y `/{locale}/cookies`, públicas e indexables. El texto de cada una está en `web/src/content/legal/{termos,privacidade,cookies}.ts`, uno por idioma, en Markdown sencillo (títulos `#`/`##`, párrafos y listas `-`); lo aportan los socios y su asesor. Mientras falte, la página dice que el texto está en preparación y cómo contactar.

## Cliente · detalles y envío

### 5 · Fotos y detalles

- **Ruta y board**: `/{locale}/cotizar/fotos` · Fotos.dc.html. \[C3.1, C3.2\]
- **Datos**: un bloque por elemento con miniaturas y contador («3/10 fotos · 0/2 vídeos»), un bloque de fotos generales y una descripción libre (máx. 2.000 caracteres, como C3.2).
- **Acciones**: añadir con dos botones, «Hacer foto» (abre la cámara del móvil) y «Elegir archivos» (galería o archivos); en escritorio solo el segundo. Cada archivo pide `POST /api/media/upload-url`, sube directo a S3 con barra de progreso y confirma con `POST /api/media/confirm`. Se puede quitar un archivo antes de enviar. «Continuar» → pantalla 6. Las fotos son recomendadas, no obligatorias.
- **Validaciones**: imágenes JPEG, PNG, HEIC o WebP de hasta 10 MB; vídeos MP4 o MOV de hasta 100 MB; 10 fotos y 2 vídeos por estancia. Se rechazan en el cliente antes de subir. JPEG, PNG y WebP se comprimen a unos 2 MP en el dispositivo; HEIC se sube tal cual porque la mayoría de navegadores no lo pueden decodificar. Las subidas anónimas se asocian a un identificador aleatorio del borrador y se unen al trabajo al enviarlo.
- **Estados**: subida fallida → miniatura con icono de reintentar. «Continuar» espera a que terminen las subidas en curso y lo indica. Sin fotos, un aviso suave: «Con fotos el precio final se parece más a la estimación».

### 6 · Dirección y fecha

- **Ruta y board**: `/{locale}/cotizar/direccion` · Direccion.dc.html. \[C4.1, C4.2\]
- **Datos**: dirección, código postal, localidad (rellenada desde la cobertura), piso o puerta y notas de acceso (ascensor, aparcamiento). Calendario de fechas preferidas: «Lo antes posible» o un rango de inicio.
- **Acciones**: el código postal llama a `GET /api/coverage/check?postalCode=` al perder el foco. «Continuar» → pantalla 7, o directamente al envío si ya hay sesión.
- **Validaciones**: código postal con formato y en cobertura; dirección obligatoria; las fechas empiezan como mínimo 3 días laborables después de hoy (ajuste `MinLeadBusinessDays` en A1; laborables = lunes a viernes en hora de Lisboa, sin festivos en el MVP) y el rango dura como mucho 60 días.
- **Estados**: fuera de cobertura → bloque con lista de espera; el borrador se conserva.

### 7 · Cuenta

- **Ruta y board**: `/{locale}/cotizar/cuenta` · Cuenta.dc.html. \[C4.3\]
- **Datos**: pestañas «Crear cuenta» y «Ya tengo cuenta». Campos: nombre, email, teléfono (+351 por defecto), contraseña, factura: por defecto «Sin NIF (consumidor final)», o «A nombre de una empresa» con NIF y razón social (decisión de 2026-11-18: toda venta lleva factura; sin NIF sale a consumidor final), aceptación de términos y privacidad y consentimiento opcional de marketing.
- **Acciones**: `POST /api/auth/register` o `POST /api/auth/login`, y a continuación `POST /api/jobs` con `Idempotency-Key` generada al entrar en la pantalla. Google OAuth aparece solo si está configurado.
- **Validaciones**: email válido; contraseña de 10 o más caracteres, repetida en «Repetir contraseña» (solo en la web; la API no la recibe); teléfono E.164; NIF portugués de 9 dígitos con dígito de control; términos obligatorios. Ver «Formularios» en Estados globales.
- **Estados**: `email_taken` → enlace a «Ya tengo cuenta» con el email precargado. Si el registro funciona pero el envío falla, se reintenta con la misma clave sin duplicar.

### 8 · Confirmación

- **Ruta y board**: `/{locale}/cotizar/enviado/{code}` · Confirmacion.dc.html. \[C4.4, C4.5\]
- **Datos**: código `PT-AAAA-NNNN`, resumen (m², rango, dirección y fechas) y línea de tiempo de lo que pasará: revisión en 2 días laborables, precio cerrado, pago de la señal y agenda.
- **Acciones**: «Ver mi trabajo» → pantalla 10. Si el estado es `pending_email`: «Confirma tu email para que revisemos tu solicitud» con reenvío (`POST /api/auth/resend-confirmation`, uno por minuto).
- **Estados**: el borrador local se borra al llegar aquí.

## Acceso (sin board)

Las rutas son las mismas en los tres idiomas (decisión de H8: sin `pathnames` traducidos). Entrar, crear cuenta, recuperar y nueva contraseña comparten una presentación propia (decisión de 2026-11-17): en escritorio, a la izquierda un panel de marca con la ilustración de la casa y tres frases de lo que ofrece Pinta (precio al momento, pintores verificados, material incluido), y a la derecha el formulario en una tarjeta; en el móvil solo la tarjeta, para que el formulario sea lo primero en pantalla.

### Entrar

- **Ruta**: `/{locale}/entrar?next=…`. \[S1\]
- **Acciones**: `POST /api/auth/login`; después vuelve a `next` (solo rutas internas) o, sin `next`, va directamente al inicio de su rol: cliente a Mis trabajos, pintor a sus trabajos y admin a Revisión (decisión de 2026-11-17). Enlace a «Crear cuenta».
- **Estados**: `invalid_credentials` como error general; cuenta bloqueada tras 5 intentos (mismo mensaje genérico).
- **Verificación en dos pasos** (SEC-08): si `login` responde `two_factor_required`, la misma tarjeta pasa a «Código de verificación» (6 dígitos, teclado numérico, `autocomplete=one-time-code`) con «Usar un código de recuperación», que cambia el campo a texto libre, y «Volver». `POST /api/auth/login/2fa`; `invalid_two_factor_code` como error general; `unauthenticated` (el paso caducó a los 5 min) vuelve al email y la contraseña.

### Crear cuenta

- **Ruta**: `/{locale}/registro`. Fuera del flujo de cotización (en el flujo, la pantalla 7). \[C4.3\]
- **Datos y validaciones**: los de la pantalla 7 sin NIF ni razón social (van con la solicitud).
- **Acciones**: `POST /api/auth/register`. La cuenta queda con sesión iniciada y el email sin confirmar; el inicio muestra «Confirma tu email» con reenvío.
- **Estados**: `email_taken` → enlace a «Entrar».

### Confirmar email

- **Ruta**: `/{locale}/confirmar-email?userId=…&token=…`, destino del enlace del email. \[C4.5\]
- **Acciones**: al abrirla llama a `POST /api/auth/confirm-email` y muestra éxito con enlace al inicio, o error (enlace caducado o no válido) con reenvío si hay sesión.

### Confirmar el email nuevo

- **Ruta**: `/{locale}/confirmar-cambio-email?userId=…&token=…` (sin el email en la URL), destino del enlace enviado al email nuevo. \[C5.8, SEC-08\]
- **Acciones**: al abrirla llama a `POST /api/auth/confirm-email-change` y muestra «Email alterado» con el email nuevo y un enlace a la cuenta, o el error: enlace caducado o no válido (pedir el cambio otra vez desde la cuenta) o `email_taken`.

## Cliente · área privada

Requiere sesión con rol `client`. Sin sesión, redirige a `/{locale}/entrar?next=…`.

### 9 · Mis trabajos

- **Ruta y board**: `/{locale}/mis-trabajos` · MisTrabajos.dc.html. \[C5.1\]
- **Datos**: `GET /api/jobs` paginado. Tarjeta con código, localidad, m², insignia de estado con color y la próxima acción («Paga la señal antes del 6 nov», «Empieza el 12 nov»). Primero los activos, después los cerrados y cancelados.
- **Acciones**: abrir un trabajo → pantalla 10; «Nueva cotización» → pantalla 1.
- **Estados**: vacío → «Aún no tienes trabajos» con botón de cotizar.

### 10 · Detalle del trabajo

- **Ruta y board**: `/{locale}/mis-trabajos/{id}` · Trabajo.dc.html. \[C5.2–C5.6, C5.8\]
- **Datos**: `GET /api/jobs/{id}`. Cabecera con estado y línea de progreso (Revisión → Precio → Señal → Agenda → Ejecución → Terminado). Según el estado:
  - `in_review`: rango estimado y plazo de revisión.
  - `site_visit`: fecha propuesta, precio de la visita (0 € por defecto) y nombre del pintor.
  - `quoted`: precio cerrado frente a estimación; desglose para el cliente como en el board Trabajo y el documento 6.3: una línea «Pintura de N elementos · m²» y una por partida extra, con IVA incluido, más total, señal y resto (nunca material desglosado, tarifas, pago al pintor ni margen); validez con cuenta atrás y notas del revisor. Justo encima del botón de pago, un bloque destacado deja claro que ahora solo se paga la señal: «Hoje paga só o sinal» con su importe en grande y debajo «O resto (X €) paga-se quando o pintor terminar»; el botón también lleva el importe («Aceitar e pagar o sinal · 1,85 €»). Así nadie confunde el total con lo que paga hoy (decisión de 2026-12-04).
  - `deposit_paid` y `scheduled`: fecha, pintor asignado (nombre, foto y teléfono si el ajuste lo permite) y saldo pendiente.
  - `in_progress`: fotos de avance del pintor (no las incidencias, que son internas).
  - `finished`: fotos del resultado y pago del saldo.
  - `expired`, `rejected` y `cancelled`: motivo y reembolso si lo hay.
- **Acciones**: «Pagar señal» → pantalla 11 (llega en H5); «Tengo dudas» (mensaje al admin por email, sin cambiar el estado, como C5.2; no hay «Pedir cambios» porque `docs/states.md` no permite volver de «Precio confirmado» a «En revisión»); «Rechazar precio» con motivo opcional (pasa a «Cancelado»); «Cancelar» con diálogo que muestra el reembolso exacto según la política (100% hasta 7 días antes, 50% después); descargar el justificante. Las valoraciones del cliente quedan fuera del MVP (`docs/prd-overview.md`).
- **Validaciones**: la cancelación exige confirmación escribiendo el código o marcando una casilla. En el diálogo, el importe que se devuelve es lo primero y lo más grande (cifra destacada sobre fondo de color), con la regla aplicada debajo;
- **Estados**: `quote_expired` → «El precio caducó» con «Pedir revisión de nuevo». Se refresca cada 30 s mientras esté en primer plano en estados que esperan al admin.

### Valorar (C5.9, no dibujado)

- **Ruta**: `/{locale}/valorar/{token}`, pública, sin sesión y sin indexar.
- **Datos**: `GET /api/reviews/{token}`: nombre de pila del pintor y si ya está valorado.
- **Acciones**: cinco estrellas (botones con `aria-pressed`, 44 px), comentario opcional (500 caracteres, contador) y «Enviar valoración» (`POST /api/reviews/{token}`).
- **Estados**: cargando; enlace no válido (404); ya valorado (agradecimiento); enviado (agradecimiento con enlace a Mis trabajos).

### 11 · Pago

- **Ruta y board**: `/{locale}/mis-trabajos/{id}/pagar?tipo=deposit|balance|site_visit` · Pago.dc.html. \[C5.3, C5.5\]
- **Datos**: importe (señal del 30%, saldo o visita técnica), resumen del trabajo y Stripe Payment Element con tarjeta, MB WAY y Multibanco según `POST /api/jobs/{id}/payments`. Tras el pago, enlace al justificante PDF simulado.
- **Acciones**: pagar. MB WAY: pide el teléfono y muestra «Acepta el pago en la app MB WAY» con cuenta atrás de 5 minutos. Multibanco: muestra entidad, referencia e importe con botón de copiar y la fecha límite; el trabajo queda en espera hasta el webhook.
- **Validaciones**: por encima de 1.000 €, aviso del límite diario habitual de MB WAY; por encima de 5.000 €, MB WAY no aparece.
- **Estados**: se considera pagado solo tras el webhook; mientras, «Confirmando el pago…» con consulta periódica. Pago fallido → mensaje de Stripe traducido y reintentar. Volver atrás no duplica pagos (mismo PaymentIntent).

### 12 · Cuenta del cliente

- **Ruta y board**: `/{locale}/cuenta` · Perfil.dc.html. \[C1.1, C4.3\]
- **Datos**: `GET /api/me`: nombre, email (con estado de confirmación), teléfono, NIF y razón social por defecto (se proponen al pedir factura), idioma y consentimiento de marketing.
- **Acciones**: editar (`PUT /api/me`), cambiar contraseña (`POST /api/me/password`), cambiar idioma (cambia también el de los emails), cerrar sesión y solicitar el borrado de la cuenta (`POST /api/me/delete-request`; lo ejecuta el admin desde Ajustes; RGPD).
- **Validaciones**: las mismas que en la pantalla 7. Cambiar el email (SEC-08) muestra el campo «Contraseña actual», obligatorio solo entonces; al guardar, el email de la cuenta sigue siendo el actual: el campo muestra el nuevo y encima aparece «Pendente de confirmação: novo@…. O email atual (…) continua ativo até abrir o link que enviámos.» con «Cancelar alteração» (vuelve a guardar con el email actual). Cambiar la contraseña anula el cambio pendiente. Una cuenta solo con Google ve el email sin poder cambiarlo.

## Pintor

Zona `/{locale}/pintor`, rol `painter`. El pintor ve su remuneración y puede descargar el protocolo de su trabajo, que incluye el total aprobado al cliente. El margen y los datos de otros pintores se reservan para administración.

### Alta por invitación

- **Ruta**: `/{locale}/pintor/alta?token=…` (sin board; formulario simple con el estilo de la pantalla 7). \[P1.1\]
- **Datos**: nombre y email, y lo que el admin haya rellenado (NIF, teléfono, zonas, IBAN), precargados desde la invitación para completarlos o corregirlos.
- **Acciones**: definir contraseña (`POST /api/auth/accept-invite`), teléfono, zonas en las que trabaja (concelhos) e IBAN (`PUT /api/painter/me`). Foto y documentos los sube el admin en H6a.
- **Validaciones**: token vigente durante 72 h (A4.2); IBAN portugués con dígito de control; documentos PDF o imagen de hasta 10 MB.
- **Estados**: token caducado → «Pide al equipo de Pinta una nueva invitación».

### P1 · Mis trabajos

- **Ruta y board**: `/{locale}/pintor` · PintorTrabajos.dc.html. \[P1.2, P1.3\]
- **Datos**: pestañas «Ofertas» (asignaciones `offered`), «Próximos», «En curso» y «Hechos» desde `GET /api/painter/jobs`. Tarjeta con localidad, fechas, m², tipo de trabajo y pago al pintor.
- **Acciones**: aceptar o rechazar una oferta (motivo opcional); abrir → P2 o P3 si es una visita.
- **Estados**: `assignment_taken` → «Este trabajo ya no está disponible» y la tarjeta desaparece. Vacío: «No tienes trabajos asignados ahora».

### P2 · Trabajo y ejecución

- **Ruta y board**: `/{locale}/pintor/trabajos/{id}` · PintorDetalle.dc.html. \[P2.1, P2.2\]
- **Datos**: dirección con enlace a mapas, notas de acceso, nombre y teléfono del cliente (botón de llamar), fecha, lista de elementos con medidas, paredes, pintura y litros previstos, fotos del cliente y notas del revisor. Material: lo entrega Pinta, con la cantidad por pintura.
- **Acciones**: «Empezar trabajo» (solo desde el día programado; `POST /api/painter/jobs/{id}/start`); subir fotos del resultado; «Marcar como terminado» con un mínimo de 3 fotos de resultado (`/finish`). Desde H8, mientras está en curso, «Fotos de avance» (`POST …/progress`; el cliente las ve en la pantalla 10) y, programado o en curso, «Reportar incidencia» con texto y fotos (`POST …/incidents`), que avisa a los admins por email y se ve en el trabajo del admin. Orden en pantalla (decisión de 2026-11-17): fotos de avance e incidencias primero y el bloque «Fotos del resultado» con «Marcar como terminado» al final, para no confundirlos. Los botones de enviar fotos son primarios (color de la marca). Cada bloque de fotos ofrece «Hacer foto» (cámara) y «Elegir archivos».
- **Validaciones**: terminar exige las fotos de resultado; no se puede empezar antes de la fecha.
- **Estados**: tras terminar queda en solo lectura con «Pendiente de cierre por Pinta».

En un trabajo "Cerrado" sin valorar, el pintor ve «Pedir valoración» (P2.4): abre la hoja de compartir del móvil con el enlace o, si no hay, lo copia.

### P3 · Visita técnica

- **Ruta y board**: `/{locale}/pintor/visitas/{id}` · PintorVisita.dc.html. \[P3.1\]
- **Datos**: `GET /api/painter/visits/{id}` (el id es el del trabajo): lo mismo que P2 sin importes, más la estimación original del cliente elemento por elemento. Aparece en P1 dentro de «Próximos» con la etiqueta «Visita».
- **Acciones**: corregir medidas, paredes, pintura y daños por elemento; añadir partidas extra propuestas (del catálogo, o libres con descripción e importe al pintor); fotos (`POST /api/painter/visits/{id}/media/upload-url`, contexto `site_visit`); nota para el revisor. `POST /api/painter/visits/{id}/report` devuelve el trabajo a «En revisión» y sus medidas pasan a ser el borrador del admin; las partidas libres llegan con el precio al cliente por fijar.
- **Validaciones**: las del editor de estancia (pantalla 3).
- **Estados**: borrador guardado localmente si se pierde la cobertura en la obra.

### P4 · Mis pagos

- **Ruta y board**: `/{locale}/pintor/pagos` · PintorPagos.dc.html. \[P4.1\]
- **Datos**: `GET /api/painter/payouts?month=AAAA-MM`: total del mes, pendiente y pagado, y lista por trabajo con importe y estado (`pending` o `paid` con fecha y referencia). IBAN enmascarado. El pago pendiente se crea al cerrarse el trabajo por el importe de la oferta aceptada.
- **Acciones**: filtrar por mes; editar el IBAN (vuelve a pedir la contraseña).
- **Estados**: vacío → «Aún no hay pagos».

## Admin

Zona `/{locale}/admin`, rol `admin`, pensada para escritorio (usable en tablet). Navegación lateral: Trabajos, Revisión, Precios, Pintores, Cobertura, Finanzas, Ajustes y Trabajos en segundo plano (Hangfire). Los dos socios tienen los mismos permisos. Toda acción queda en el historial del trabajo con autor y fecha.

**Verificación en dos pasos obligatoria** (SEC-08, decisión de 2026-11-30): mientras `twoFactorEnabled` de `GET /api/auth/me` sea falso, el área admin muestra arriba una banda fija «Ative a verificação em dois passos para usar a área de admin.» y, en lugar de la pantalla pedida, la configuración: 1) el QR y la clave manual en grupos de 4 con «Copiar» (`POST /api/auth/2fa/setup`), 2) el campo del primer código (`POST /api/auth/2fa/enable`; error en el campo si no es correcto), 3) los 10 códigos de recuperación con «Copiar» y «Descargar .txt» y la casilla «Guardei os códigos num lugar seguro», que habilita «Continuar». Los códigos no se vuelven a mostrar. Después la sesión sigue y se ve la pantalla pedida. La sesión de admin dura 12 horas desde el login; al caducar sale el diálogo «Sesión caducada».

### A1 · Precios y simulador

- **Ruta y board**: `/{locale}/admin/precios` · AdminPrecios.dc.html. \[A1.1–A1.8\]
- **Datos**: pestañas Pinturas (precio por litro, rendimiento, manos, activa), Superficies (tarifa al cliente, pago al pintor y factor de dificultad), Ocupación, Tallas por tipo de estancia, Reglas (mínimo y máximo del trabajo, umbral Premium, desperdicio, IVA, rango, señal, margen mínimo, validez). Simulador lateral con un trabajo de ejemplo editable y el desglose completo de `POST /api/admin/quotes/simulate`.
- **Acciones**: editar en línea y «Guardar cambios» (`PUT /api/admin/catalog/*`, `PUT /api/admin/settings`). Los cambios solo afectan a las cotizaciones nuevas; las versiones existentes conservan su `snapshot_precios`. Nombres traducibles en pt, es y en.
- **Validaciones**: importes ≥ 0; porcentajes entre 0 y 100; mínimo < máximo; no se puede desactivar una pintura sugerida por defecto sin elegir otra.
- **Estados**: `concurrency_conflict` → «Otro socio cambió estos precios» con recargar. Cambios sin guardar → aviso al salir.
- **Pendiente**: el board menciona un «descuento de huecos» (puertas y ventanas), pero el documento 6.3 no define esa regla. No se implementa en H1; si se quiere, se define primero en `docs/pricing-engine.md` y en el script de referencia.

### A2 · Revisión de solicitudes

- **Ruta y board**: `/{locale}/admin/revision` y `/{locale}/admin/trabajos/{id}` · AdminRevision.dc.html. \[A2.1–A2.9\]
- **Datos**: cola de trabajos `in_review` ordenada por antigüedad, con semáforo del plazo de 2 días laborables. Detalle: datos del cliente, dirección, ocupación, fechas, elementos con fotos y vídeos (visor a pantalla completa), descripción y borrador de cotización con desglose interno (material, mano de obra, pago al pintor, margen y % con alerta por debajo del 20%).
- **Acciones**: ajustar elementos; añadir partidas extra (importe al cliente y al pintor); marcar Premium a mano; guardar borrador (`PUT …/draft-quote`); confirmar el precio y enviarlo al cliente (`POST …/confirm-quote`); pedir visita técnica eligiendo socio o pintor activo que cubra el concelho, fecha y precio (`POST …/site-visit`); ver el informe de la visita del pintor (notas, fotos) junto al borrador que crea, con las partidas libres por poner precio; rechazar con motivo (`POST …/reject`); nota interna.
- **Validaciones**: confirmar con margen < 20% pide confirmación explícita; motivo obligatorio al rechazar y al fijar el subtotal a mano. Los errores del borrador salen debajo de su campo (por ejemplo, el del motivo del ajuste); los que no tienen campo visible, en un aviso arriba con solo el mensaje, nunca el nombre técnico del campo (decisión de 2026-12-04).
- **Estados**: cola vacía → «Todo revisado».

### Tablero de trabajos (no dibujado)

- **Ruta**: `/{locale}/admin/trabajos`. \[A3.1–A3.5\]
- **Datos**: tabla filtrable por estado, fechas, localidad, pintor y Premium, con búsqueda por código, cliente o email. Columnas: código, cliente, localidad, estado, total, margen, pintor (el asignado o, si solo hay una oferta abierta, ese pintor marcado «oferta»), fecha programada y última actividad. Exportar a CSV. La lista y el tablero se ordenan por la última actividad, de la más reciente a la más antigua: cualquier cosa que se haga con el trabajo (estado, oferta o respuesta del pintor, fotos de avance, incidencia, borrador de precio, pregunta del cliente) lo sube arriba (`docs/data-model.md`, «Actividad del trabajo»). Las tarjetas del tablero y del móvil muestran también el pintor y la última actividad (decisión de 2026-11-17).
- **Acciones**: abrir el detalle (el mismo de A2 con pestañas Cotización, Versiones, Pagos, Asignación, Archivos e Historial); asignar u ofrecer a un pintor (`POST …/assignments`); con una oferta abierta, la pestaña Asignación muestra a quién y desde cuándo, y en lugar del formulario el botón «Retirar oferta», que pide confirmación (`POST …/assignments/{assignmentId}/withdraw`); solo hay una oferta abierta a la vez; programar fecha (en H5, al pasar a «Programado» el admin indica la fecha; en H6 viene de la asignación); forzar transición con motivo (`POST …/transition`, solo transiciones válidas de la tabla de estados); pestaña Pagos con pagos, reembolsos y justificantes; cancelar con reembolso calculado (`POST …/cancel`); cerrar el trabajo.
- **Estados**: transición inválida → `invalid_transition` traducido.

### Pintores (no dibujado)

- **Ruta**: `/{locale}/admin/pintores`. \[A4.1–A4.4\]
- **Datos**: lista con estado (invitado, activo, inactivo), zonas, trabajos hechos, valoración media y pagos pendientes. Ficha con datos, documentos, IBAN enmascarado y su historial. Encima de los documentos, la lista «Para estar en regla» (A4.3): NIF, IBAN, identificación, seguro, alta de actividad, certidão de Finanças y certidão de Segurança Social, cada uno con «Al día», «Caduca pronto», «Caducado» o «Falta», y un resumen «N de 7 al día». Tarjeta «Valoraciones de clientes» (A4.4): media, número y cada valoración con estrellas, comentario, cliente, trabajo y fecha, y «Ocultar comentario» / «Mostrar comentario».
- **Acciones**: invitar (nombre y email; envía el enlace de alta), reenviar la invitación, activar o desactivar, editar zonas.
- **Estados**: `email_taken` al invitar → bajo el email, «ya tiene una cuenta en Pinta (cliente, admin o pintor)»: una cuenta tiene un solo rol, así que hay que usar otro email o eliminar antes esa cuenta (C5.8).

### Cobertura (no dibujado)

- **Ruta**: `/{locale}/admin/cobertura`. Llega en H4; en H3 solo existen la comprobación pública y la lista de espera.
- **Datos**: concelhos del distrito de Lisboa con interruptor activo y prefijos postales asociados; lista de espera con exportación.
- **Acciones**: activar o desactivar zonas; añadir prefijos.

### Finanzas (no dibujado)

- **Ruta**: `/{locale}/admin/finanzas`. \[A5.1–A5.4\]
- **Datos**: `GET /api/admin/finance/summary?month=`: ingresos sin IVA (trabajos cerrados en el mes y señales retenidas de cancelaciones), IVA, material, pagos a pintores (el importe real del pago si existe), margen bruto y %, costes operativos por categoría (las comisiones de Stripe son costes de «comisiones de pago»), beneficio y la mitad de cada socio. Trabajos del mes y lista de pagos a pintores pendientes.
- **Acciones**: añadir, editar y borrar costes operativos (categoría cerrada, fecha, importe y descripción); marcar un pago a pintor como hecho (fecha y referencia; el pintor lo ve en P4); cerrar un mes ya terminado (`CIERRE_MENSUAL`, congela las cifras; exige confirmación); exportar CSV.
- **Validaciones**: un mes cerrado no admite cambios de costes (`period_closed`); el mes en curso no se puede cerrar. Marcar pagos a pintores sigue permitido (es caja, no reparto).

### Ajustes (no dibujado)

- **Ruta**: `/{locale}/admin/ajustes`.
- **Datos y acciones**: desde H7, la cola de «Supresión de cuentas» (C5.8): clientes que la pidieron, con «Anonimizar» y una confirmación que lista los trabajos que se cancelarán y sus reembolsos. Desde H8, solo en Development, «Restablecer datos de demo» con confirmación (`POST /api/admin/demo/reset`). Desde 2026-11-30, bloque «Seguridad» (SEC-08): verificación en dos pasos activa, cuántos códigos de recuperación quedan y «Gerar novos códigos» (`POST /api/auth/2fa/recovery-codes`; los muestra una vez, como al activarla). Bloque «Catálogo» (A1.9): «Exportar catálogo» descarga `catalogo-pinta-AAAA-MM-DD.json` (`GET /api/admin/catalog/export`); «Importar catálogo» elige un archivo `.json`, pide confirmación («Se actualizarán los precios, la cobertura y la configuración con los del archivo. No se borra nada.») y llama a `POST /api/admin/catalog/import`; al terminar, «Catálogo importado: N creados, M actualizados». Un archivo que no es JSON o un 422 muestran el error sin cambiar nada. Más adelante: datos de la empresa para facturas, teléfono del cliente visible al pintor (sí o no), plazo de revisión, días de antelación mínimos y plantillas de email por idioma (solo lectura en el MVP).

## Soporte (no dibujado)

### Reportar un problema (T1.1)

- **Dónde**: «Reportar un problema» en el menú de cuenta de clientes y pintores; abre un diálogo, no una página.
- **Datos y acciones**: «Qué ha pasado» (textarea, 10–2000, contador), «Añadir captura» (una imagen JPG, PNG o WebP de hasta 10 MB, subida con URL firmada) y «Enviar». La URL de la página y el navegador se envían sin mostrarse.
- **Estados**: enviando; enviado (toast «Gracias, lo revisamos» con enlace a Mis tickets); 429 con el mensaje del límite; error con reintento.

### Mis tickets (T1.2)

- **Ruta**: `/{locale}/soporte`, para clientes y pintores.
- **Datos**: `GET /api/support/tickets` y el detalle `GET /api/support/tickets/{id}`. Lista con estado (Abierto, Cerrado), fecha y primera línea; detalle con la conversación (mensajes del usuario a la derecha, de Pinta a la izquierda) y la captura.
- **Acciones**: «Responder» mientras está abierto (`POST /api/support/tickets/{id}/messages`); «Reportar un problema».
- **Estados**: vacío («Todavía no has reportado nada»), cargando, error con reintento.

### Admin › Tickets (A6.1)

- **Ruta**: `/{locale}/admin/tickets`; entrada «Tickets» en la navegación lateral.
- **Datos**: `GET /api/admin/tickets?status=open|closed`, del más antiguo al más reciente. Detalle `GET /api/admin/tickets/{id}` con usuario (nombre, email, rol), página, navegador, captura y conversación.
- **Acciones**: «Responder», «Cerrar» y «Reabrir».
- **Estados**: vacío por pestaña, cargando y error con reintento.

## Escritorio, componentes y estados globales

### Puntos de corte

| Ancho | Comportamiento |
| --- | --- |
| < 768 px | Una columna; barra inferior en el área del cliente y del pintor; hojas inferiores para editar. |
| 768–1023 px | Contenido centrado a 640 px; las hojas pasan a diálogos laterales. |
| ≥ 1024 px | Cliente: cabecera con navegación y sin barra inferior. Constructor en tres columnas (D2): esquema, editor de estancia y estimación fija, sin hojas inferiores. Detalle del trabajo en dos columnas (D3): estado y línea de tiempo a la izquierda, desglose y pago a la derecha. Landing en D1. Admin con navegación lateral. |

### Componentes compartidos

- `RoomSchema` y `RoomEditor`: el esquema y la vista cenital con paredes A–D seleccionables. Mismo componente en el cliente, en P3 y en A2 (en modo solo lectura o editable).
- `PriceRange`, `Money` y `Area`: formato de importes y m² por idioma.
- `JobStatusBadge` y `JobTimeline`: color e icono por `JobStatus`; un único mapa en el código.
- `MediaUploader` y `MediaGallery`: subida directa con URL firmada, progreso, límites y visor.
- `QuoteBreakdown`: con variantes `client`, `painter` (solo su pago) y `admin` (desglose completo y margen). La variante se decide en el servidor por rol; el cliente nunca recibe campos que no le tocan.
- `ConfirmDialog`, `EmptyState`, `ErrorState` y `Skeleton`.
- **Cabecera** (`AppHeader`), la misma en todas las áreas (portada, entrar y registro, cliente, pintor, cotizador, admin, páginas de estado y «solicitud enviada»). No es una barra: dos piezas de cristal que flotan en una fila fija arriba (decisión de 2026-11-11, `plans/010-glass-header-morph.md`):
  - **Izquierda**: una píldora con el logo. El logo lleva al inicio de cada rol cuando hay sesión (cliente: Mis trabajos; pintor: Mis trabajos del pintor; admin: Revisión) y a la portada sin sesión (decisión de 2026-11-17); a la portada se vuelve también al cerrar sesión. En el cotizador lleva también «volver». En la portada, el logo y los enlaces a las secciones (escritorio) van sin píldora, con su estilo original, y esa cabecera se desplaza con la página en lugar de quedarse fija (decisión de 2026-11-11).
  - **Derecha**: controles redondos de 40 px. **Tema** (sol o luna): un botón que alterna entre claro y oscuro con cada toque, sin panel (decisión de 2026-11-16). **Idioma**: abre un panel con PT, ES y EN (cambia el idioma de la interfaz; el de los emails sigue en «Cuenta»). **Cuenta**: sin sesión, enlace a «Entrar»; con sesión, sus iniciales y un panel por rol: cliente (Mis trabajos, Cuenta, Salir), pintor (Mis trabajos, Pagos, Salir) y admin (Panel, Salir). En la portada, con sesión, en lugar de las iniciales hay un enlace con texto al área de su rol: «Mis trabajos» (cliente y pintor) o «Panel» (admin) (decisión de 2026-11-16).
  - El panel crece desde su control y vuelve a él al cerrarse; los controles vecinos se apartan con él y, si en el móvil no hay sitio, se desvanecen mientras está abierto (`docs/motion.md`). Al cerrar, el foco vuelve al control.
  - En el admin, la navegación sigue en la barra lateral (escritorio) o bajo la cabecera (móvil).
  - **Avisos** (campanita), con sesión, entre tema y cuenta (decisión de 2026-11-17). Ver «Avisos» abajo.

### Avisos

- **Ruta**: el panel de la campanita en la cabecera y la página `/{locale}/avisos` con la lista completa. Para los tres roles, cada uno solo con los suyos. Qué recibe cada rol: `docs/integrations.md`, «Avisos y notificaciones push».
- **Datos**:
  - La campanita muestra un punto con el número de avisos no leídos (9+ a partir de 10).
  - El panel lista los 20 últimos con icono, texto, código del trabajo y hace cuánto; los no leídos van marcados. Abajo, «Ver todos» y el interruptor «Avisos en este dispositivo».
  - La página `/avisos` muestra lo mismo, paginado, con «Marcar todo como leído».
  - El texto lo compone la web en el idioma de la interfaz a partir del tipo de aviso y sus datos.
- **Acciones**:
  - Pulsar un aviso lo marca como leído y lleva a su trabajo: el admin a `/admin/trabajos/{id}`, el pintor a `/pintor/trabajos/{id}` y el cliente a `/mis-trabajos/{id}`. Excepciones del pintor: las ofertas nuevas o retiradas y los trabajos cancelados llevan a sus trabajos (`/pintor`), que abren en la pestaña Ofertas cuando hay alguna, porque una oferta aún no es su trabajo. Los avisos sin trabajo llevan a la pantalla que les corresponde (Ajustes, Pintores).
  - El interruptor pide permiso al navegador solo al activarlo, nunca al cargar la página, y registra el dispositivo para el push. Desactivarlo lo da de baja.
  - **Invitación** (decisión de 2026-11-17): en pantallas táctiles, con sesión, si el push se puede activar en ese dispositivo y aún no está activado, aparece una vez una tarjeta inferior «¿Te avisamos en este móvil?» con «Activar avisos» y «Ahora no». «Activar avisos» lanza el permiso del sistema, que el navegador solo enseña tras un toque. «Ahora no» la oculta 14 días en ese dispositivo (`localStorage`); no aparece si el permiso está bloqueado, si el navegador no admite push o si el iPhone no tiene la app instalada.
- **Estados**:
  - Sin avisos: «No tienes avisos».
  - Carga con esqueleto; error con «Reintentar».
  - El contador se refresca cada 30 s y al volver a la pestaña.
  - El interruptor explica, según el caso: el navegador no admite push; el permiso está bloqueado (con cómo reactivarlo en el navegador); en iPhone hace falta instalar la app en la pantalla de inicio (enlace a la invitación de instalar); o el servidor no tiene el push configurado (sin claves VAPID), y entonces el interruptor no aparece.

### Estados globales

- **Precios con y sin IVA** (decisión de 2026-11-18): al cliente se le muestra siempre el precio con IVA como cifra principal, porque la ley portuguesa de indicación de precios lo exige a particulares, y debajo, más pequeño, «X € sin IVA». Se aplica a la estimación (barra del constructor, pantalla 4 y pantalla 8), a la lista de Mis trabajos y al precio cerrado de la pantalla 10. En los rangos estimados el importe sin IVA se calcula con el IVA del catálogo (`vatPct` en `GET /api/catalog`); en el precio cerrado es el total menos su IVA.

- **Toasts**: éxito (3 s), error (8 s, con botón para cerrarlo antes) y deshacer (5 s). Todos se pausan mientras el puntero está encima. Arriba en móvil y abajo a la derecha en escritorio.
- **Confirmar identidad** (SEC-08): un `403 reauthentication_required` en cualquier petición abre el diálogo «Confirme a sua identidade» con la contraseña (o, para un admin con la verificación activa, «Usar o código da app»), `POST /api/auth/reauthenticate`, y al confirmar repite la operación sola; «Cancelar» la deja sin hacer con el error habitual. Un error de contraseña o código se muestra en el campo.
- **Sesión caducada**: un 401 en cualquier petición de una pantalla con sesión (no en entrar, registro ni recuperar) → diálogo «Tu sesión ha caducado» con «Entrar», que vuelve a la misma página; el borrador local se conserva.
- **Sin conexión**: banda superior «Sin conexión». El constructor sigue funcionando (el área se calcula en el cliente; la estimación queda pendiente). Las acciones que escriben quedan desactivadas.
- **PWA**: manifiesto con nombre, iconos y colores de la paleta B (`#0F766E` y `#F2B705`); el service worker cachea la estructura de la app y los textos, nunca las respuestas de la API con datos personales. Invitación a instalar en la pantalla 8 tras enviar la solicitud: botón «Instalar» donde el navegador lo ofrece y, en iOS, la indicación «Compartir › Añadir a pantalla de inicio»; cerrada una vez, no vuelve. El service worker solo se registra en el build de producción.
- **Errores 404 y 500**: páginas propias traducidas con enlace a inicio y una ilustración: una brocha triste (404, caída junto a una gota) o con la pintura derramada (500), en los colores de la marca y adaptada al tema oscuro.
- **Formularios** (decisión de 2026-11-17):
  - Contraseñas con un botón de ojo para mostrarlas u ocultarlas; al crear o cambiar una contraseña, un segundo campo «Repetir contraseña» que debe coincidir.
  - NIF con máscara `123 456 789` mientras se escribe; se envía solo con los 9 dígitos.
  - Los textos se envían sin espacios al principio ni al final (email, nombre, teléfono, NIF, dirección, referencias…), y la API los recorta también. Las descripciones largas conservan sus saltos de línea interiores.
  - Fechas con un calendario propio con el estilo de Pinta (en lugar del selector nativo del navegador): campo con la fecha escrita en el idioma, y un panel con el mes, flechas y días; respeta mínimo y máximo, y se maneja con teclado (flechas, Re Pág/Av Pág, Inicio/Fin, Escape).
- **Tema**: el del sistema por defecto. El botón de la cabecera pasa al contrario del que se ve (claro ↔ oscuro) y esa elección se guarda en el navegador de ese dispositivo (`localStorage`, no es una cookie). La página se pinta ya en el tema elegido, sin destello. El manifiesto PWA y los emails siguen en claro. Paleta y contrastes en `plans/011-dark-mode.md` y `web/src/app/globals.css`.
- **Cookies**: solo técnicas en el MVP (sesión, antiforgery e idioma); banner informativo sin opciones de seguimiento. Las visitas se cuentan con Umami, sin cookies ni IP (decisión de 2026-12-14), por eso no hace falta pedir consentimiento: `docs/integrations.md`, «Analítica de visitas».

## Protocolo de trabajo y entrega

Al aceptar la oferta se genera el PDF de Pinta en el idioma del cliente con el trabajo, la fecha prevista, las partes, la dirección, el alcance y el total aprobado con IVA. Se firma antes de arrancar y otra vez al entregar, con una lista de comprobación y espacio para observaciones. El pintor puede descargarlo desde el detalle de su trabajo. El administrador puede descargarlo en la pestaña Asignación.

El documento se firma dos veces y cada firma se registra aparte (P2.3): **Inicio**, desde «Programado», y **Entrega**, desde «En curso». Para cada una, el pintor puede adjuntar un PDF o hasta cuatro fotos del documento firmado (10 MB por archivo). Si lo entrega en papel, un administrador confirma «Recibido en persona». La ficha muestra el canal, quién lo registró y cuándo, y permite abrir los archivos subidos. La recepción es independiente del ciclo del trabajo, incluidos el cierre y el cobro del saldo. Se aplica a las nuevas aceptaciones.

Avisos sin bloqueo (P2.3):
- **Pintor:** banda ámbar en la tarjeta mientras falte una firma que ya toca (inicio desde «En curso», entrega desde «Finalizado»). Al pulsar «Empezar trabajo» sin la de inicio, un diálogo con «Descargar PDF» y «Empezar igualmente». El diálogo de «Marcar como terminado» recuerda subir la de entrega si falta.
- **Admin:** en Trabajos, insignia «Sin protocolo» en la fila y filtro del mismo nombre (`missingProtocol=true`). En la pestaña Asignación, el estado de cada firma.
- **Cliente:** en `/mis-trabajos/{id}`, la tarjeta «Protocolo firmado» con los archivos de inicio y de entrega cuando existen; no aparece si el trabajo no tiene protocolo.
