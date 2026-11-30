# Pinta — Fase 6.2: PRD · Requisitos Funcionales

> Fuente: documento 6.2 del PRD de Pinta (https://claude.ai/artifact/N7aXoZESRjfv7xcVedtuFb). Si este archivo y el documento difieren, manda el documento.

Cada historia tiene un identificador estable y criterios de aceptación en formato Dado / Cuando / Entonces, pensados para convertirse en tests. Los identificadores se usan en ramas, commits y tests (por ejemplo, `C2.3`). Las fórmulas están en el documento 6.3 y las pantallas en el 6.4.

## Cliente: inicio y constructor

**C1.1 · Landing.** Como visitante quiero entender la oferta y empezar a cotizar.

- Dado un visitante sin idioma guardado, cuando abre la web, entonces la ve en portugués.
- Dado cualquier página, cuando cambia el idioma, entonces la URL pasa a `/es` o `/en`, el contenido cambia y la elección se recuerda en el dispositivo.
- Cuando pulsa "Cotizar gratis", entonces llega al paso 1 del asistente.

**C2.1 · Tipo de trabajo.** Como cliente quiero elegir qué voy a pintar.

- Dado el paso 1, cuando elige superficie suelta, habitación o vivienda y pulsa Continuar, entonces llega al constructor de ese tipo.
- Dado un borrador con datos, cuando cambia de tipo, entonces se le pide confirmación antes de descartarlos.

**C2.2 · Superficie suelta.** Como cliente quiero cotizar una pared, un techo o una fachada.

- Dado el constructor de superficie, cuando elige el tipo e introduce largo y alto válidos, entonces ve el área al instante y el rango de precio tras un máximo de 500 ms.
- Cuando introduce una medida fuera de rango (6.3), entonces ve el error junto al campo y no se calcula el precio.

**C2.3 · Habitación.** Como cliente quiero describir una habitación tocando sus paredes y su techo.

- Dado el editor de estancia, entonces por defecto están marcadas las 4 paredes y el techo, con talla M y la pintura sugerida para el tipo.
- Cuando toca una pared o el techo, entonces cambia su estado, se anuncia al lector de pantalla y el área se recalcula al instante.
- Cuando cambia entre talla y medidas exactas, entonces el área y el precio se recalculan; las medidas exactas parten de las de la talla elegida.
- Dado que desmarca todas las paredes y el techo, cuando intenta guardar, entonces ve "Selecciona al menos una pared o el techo".

**C2.4 · Vivienda.** Como cliente quiero describir mi casa como un conjunto de estancias.

- Dado que elige vivienda completa, entonces el esquema empieza con sala, cocina, baño y un dormitorio en talla M, marcados "Sin describir", y el botón "Añadir estancia". Una estancia sin describir no entra en el precio hasta que la abre y la guarda.
- Cuando añade una estancia, entonces elige su tipo y se crea con nombre por defecto ("Dormitorio 2").
- Cuando duplica, renombra o elimina una estancia, entonces el esquema y el total se actualizan.
- Dado el esquema, entonces cada estancia muestra si está descrita y su área, y la barra inferior muestra estancias descritas, área total y rango provisional.
- Cuando elige la ocupación (vacía, con muebles, habitada), entonces el precio se recalcula.
- Dado un máximo de 30 estancias, cuando intenta añadir la 31.ª, entonces el botón está deshabilitado con una explicación.

**C2.5 · Pintura.** Como cliente quiero elegir la pintura de cada estancia.

- Dado un tipo de estancia, entonces aparece preseleccionada y marcada como "Sugerida" la pintura de la tabla de 6.3.
- Cuando elige otra, entonces el precio se recalcula.

**C2.6 · Daños.** Como cliente quiero avisar de humedad o grietas.

- Cuando marca "Hay humedad, grietas o desconchados" en una estancia, entonces esa estancia muestra la etiqueta "Humedad", el rango se amplía y la estimación muestra un aviso de posible trabajo extra.

**C2.7 · Borrador.** Como cliente no quiero perder lo que llevo.

- Dado un borrador en curso, cuando cierra o recarga la página y vuelve, entonces recupera tipo, estancias, ocupación y paso.
- Dado un borrador de más de 30 días, cuando vuelve, entonces empieza de cero.

**C2.8 · Estimación.** Como cliente quiero ver un precio antes de dar mis datos.

- Dado al menos un elemento válido, cuando pulsa "Ver mi precio", entonces ve el rango con IVA, el área total y el resumen por estancia.
- Dado que aplica el mínimo, entonces ve la etiqueta "Trabajo mínimo".
- Dado que supera el máximo, entonces no ve rango sino "Te enviaremos una cotización personalizada" y puede continuar igualmente.
- Entonces nunca ve tarifas, desglose de material ni margen.

## Cliente: detalles, cuenta y envío

La numeración de C3–C4 se ha revisado respecto a la Fase 3, porque la estimación se movió antes de los detalles (C2.8).

**C3.1 · Fotos y vídeos.** Como cliente quiero enseñar el estado de mi casa.

- Dado el paso de detalles, entonces ve una tarjeta por estancia con sus fotos y vídeos y botones Foto y Vídeo.
- Cuando sube una foto, entonces se comprime en el dispositivo a unos 2 MP, se sube directamente al almacenamiento y aparece su miniatura con una barra de progreso.
- Dado un límite de 10 fotos y 2 vídeos por estancia y 100 MB por vídeo, cuando lo supera, entonces ve el error y el archivo no se sube.
- Dado un tipo de archivo no permitido, cuando lo elige, entonces ve "Formato no admitido".
- Dada una estancia con daños, entonces ve la indicación de añadir una foto de cerca de la zona afectada.
- Puede continuar sin fotos; ve cuántas estancias tienen al menos una.

**C3.2 · Descripción.** Cuando escribe una descripción libre (máximo 2.000 caracteres), entonces se guarda con el borrador.

**C4.1 · Dirección.** Como cliente quiero indicar dónde es el trabajo.

- Cuando introduce un código postal con formato `NNNN-NNN` de un concelho cubierto, entonces ve "Trabajamos en tu zona".
- Dado un código postal fuera de cobertura, entonces ve el aviso, no puede continuar y puede dejar su email para cuando lleguemos a su zona.
- Dirección, código postal y localidad son obligatorios.

**C4.2 · Fecha preferida.** Cuando elige "Lo antes posible" o un rango de fechas futuras en el calendario, entonces queda guardado; no puede elegir fechas pasadas ni rangos de más de 60 días.

**C4.3 · Cuenta.** Como cliente quiero crear mi cuenta en el último paso.

- Cuando elige Google, entonces crea la cuenta o entra con ella y vuelve al envío con el borrador intacto.
- Cuando elige email, entonces debe indicar nombre, email, teléfono con prefijo y contraseña de al menos 10 caracteres, y aceptar términos y privacidad.
- Cuando marca "Factura a nombre de una empresa", entonces NIF (9 dígitos, válido) y nombre fiscal pasan a ser obligatorios.
- Dado un email ya registrado, entonces ve la opción de entrar con su cuenta.
- Dado un cliente con sesión iniciada, entonces este paso solo pide confirmar sus datos.

**C4.4 · Envío.** Como cliente quiero enviar mi solicitud.

- Cuando envía, entonces se crea el trabajo con su código (`PT-AAAA-NNNN`), la versión de cotización de origen "estimación" con la copia de precios, las estancias, las fotos confirmadas y la dirección; y el borrador del dispositivo se borra.
- Dado un email confirmado, entonces el trabajo queda "En revisión". Si no, queda "Pendiente de email" y recibe el email de confirmación.
- Entonces ve la pantalla de confirmación con el código, los próximos pasos y el plazo de 2 días laborables.
- Dado un fallo de red, cuando reintenta, entonces no se crea un trabajo duplicado (clave de idempotencia).

**C4.5 · Confirmación de email.** Cuando abre el enlace del email, entonces su cuenta queda confirmada y sus trabajos "Pendiente de email" pasan a "En revisión". El enlace caduca a las 48 horas y puede pedir otro.

## Cliente: mis trabajos, pagos y cancelación

**C5.1 · Mis trabajos.** Como cliente quiero ver el estado de mis trabajos.

- Dado que tiene trabajos, entonces los ve en "Activos" (no cerrados ni cancelados) e "Historial", del más reciente al más antiguo, cada uno con estado y barra de progreso.
- Dado un trabajo que espera su respuesta, entonces aparece destacado con el botón "Revisar y aceptar".
- Dado que no tiene trabajos, entonces ve una invitación a cotizar.

**C5.2 · Precio confirmado.** Como cliente quiero decidir sobre el precio final.

- Dado un trabajo en "Precio confirmado", entonces ve el total con IVA, la estimación inicial, las partidas extra con su precio, la nota del revisor, la fecha límite de validez, la señal y el resto.
- Cuando acepta, entonces pasa a la pantalla de pago de la señal.
- Cuando rechaza, entonces indica un motivo opcional, el trabajo pasa a "Cancelado" y el admin recibe aviso.
- Cuando pulsa "Tengo dudas", entonces envía un mensaje al admin (por email) sin cambiar el estado.

**C5.3 · Pago.** Como cliente quiero pagar la señal y el resto.

- Dada la pantalla de pago, entonces ve los métodos según el importe (regla de 6.3 / Integraciones): tarjeta, MB WAY y Multibanco; MB WAY con aviso por encima de 1.000 € y oculto por encima de 5.000 €.
- Cuando paga con tarjeta o MB WAY y Stripe confirma, entonces ve "Pago recibido" y el trabajo pasa a "Señal pagada" (o "Cerrado" si era el resto) solo tras el webhook.
- Cuando elige Multibanco, entonces ve entidad, referencia, importe y fecha límite, y los recibe por email; el estado cambia cuando llega el webhook.
- Dado un pago fallido o cancelado, entonces ve el motivo y puede reintentar con otro método.
- Dado un precio expirado, entonces no puede pagar.

**C5.4 · Programación.** Dado un trabajo "Programado", entonces ve la fecha y el pintor (nombre, foto y sello de verificado).

**C5.5 · Final del trabajo.** Dado un trabajo "Finalizado", entonces ve las fotos del resultado y el botón para pagar el resto.

**C5.9 · Valorar al pintor.** Como cliente quiero valorar el trabajo del pintor (decisión de 2026-11-30).

- Cuando el trabajo pasa a "Cerrado", entonces se crea una invitación con un enlace de un solo uso (`/{locale}/valorar/{token}`) que le llega por email y como aviso, y que también ve en su trabajo.
- Cuando abre el enlace, sin necesidad de iniciar sesión, entonces elige de 1 a 5 estrellas y puede escribir un comentario de hasta 500 caracteres. Una sola valoración por trabajo: el enlace ya usado muestra «Gracias, ya valoraste este trabajo».
- Dado un trabajo con pintor asignado, entonces ve junto a su nombre la media y el número de valoraciones, y los últimos comentarios visibles de otros clientes (solo el nombre de pila de quien valora).
- La valoración interna de 1 a 5 del admin (A4.4) es aparte y nunca se muestra al cliente.

**C5.6 · Cancelación.** Como cliente quiero poder cancelar antes de que empiece.

- Dado un trabajo antes de "En curso", cuando pulsa Cancelar, entonces ve el importe que se le devolverá según la política antes de confirmar.
- Cuando confirma, entonces el trabajo pasa a "Cancelado", se lanza el reembolso en Stripe y recibe el email.
- Dado un trabajo "En curso" o posterior, entonces la opción no aparece.

**C5.7 · Recotización.** Dado un trabajo "Expirado", cuando pulsa "Pedir nuevo precio", entonces vuelve a "En revisión" y se creará una nueva versión de cotización con los precios vigentes.

**C5.8 · Cuenta.** Como cliente quiero gestionar mis datos.

- Puede editar nombre, teléfono, idioma, datos de facturación y avisos por email.
- Puede cambiar su email dando la contraseña actual: el email actual sigue valiendo hasta que abre el enlace enviado al nuevo (48 h), y el actual recibe un aviso del cambio pedido. Al confirmarlo se cierran sus demás sesiones (SEC-08).
- Puede cerrar sesión.
- Puede pedir la supresión de su cuenta: los admins reciben el aviso y la ejecutan desde Ajustes; entonces sus datos personales se anonimizan, sus trabajos activos se cancelan con la política habitual y los registros contables se conservan.

## Admin: precios, simulador y revisión

**A1.1–A1.5 · Catálogo.** Como admin quiero mantener pinturas, superficies, tallas de estancia, modificadores y partidas extra.

- Cuando crea o edita un elemento, entonces se valida (importes ≥ 0 con 2 decimales, rendimiento > 0, factores entre 0,5 y 3, nombres en PT obligatorios y ES/EN opcionales con PT como respaldo) y se registra quién y cuándo.
- Cuando desactiva un elemento, entonces deja de ofrecerse en nuevas cotizaciones pero las existentes lo conservan. No se puede borrar.
- Dado un elemento usado como sugerencia de un tipo de estancia, cuando intenta desactivarlo, entonces se le pide elegir otra sugerencia.

**A1.6 · Configuración global.** Cuando edita cualquier parámetro global de 6.3 (mínimo, máximo, Premium, rango, señal, validez, margen mínimo, visita, cancelación, plazo, límites de archivos, visibilidad del teléfono, IVA), entonces aplica a las cotizaciones nuevas desde ese momento.

**A1.7 · Cobertura.** Cuando añade o desactiva un prefijo de código postal con su concelho, entonces la validación de direcciones lo refleja al instante.

**A1.8 · Simulador.** Como admin quiero probar tarifas antes de cambiarlas.

- Cuando introduce elementos de prueba, entonces ve el desglose completo (líneas, litros, material, mano de obra, pintor, subtotal, IVA, total, margen y rango) con la configuración actual.
- El simulador no guarda nada.

**A1.9 · Exportar e importar el catálogo.** Como admin quiero llevar los precios de un entorno a otro (de Demo a Producción) sin teclearlos de nuevo.

- Cuando pulsa «Exportar catálogo», entonces descarga un archivo JSON con pinturas, superficies, tallas de estancia, ocupación, partidas extra, cobertura y la configuración global. Cada elemento va por su clave; la pintura sugerida de cada estancia, por la clave de la pintura.
- Cuando importa un archivo y lo confirma, entonces cada elemento se crea o se actualiza por su clave (la cobertura, por su prefijo), la configuración global se sobrescribe y nada se borra. Ve cuántos elementos se crearon y cuántos se actualizaron.
- Si el archivo tiene algún error, no se guarda nada y ve los campos que fallan.

**A2.1 · Bandeja de revisión.** Dados trabajos "En revisión", entonces los ve del más antiguo al más reciente con un semáforo: verde si quedan más de 24 h laborables del plazo, ámbar si menos, rojo si está vencido. Los "Pendiente de email" aparecen aparte, sin semáforo.

**A2.2 · Detalle.** Cuando abre una solicitud, entonces ve cliente, dirección, fechas, ocupación, estancias con medidas, fotos y vídeos, descripción, daños declarados y el desglose interno de la versión vigente.

**A2.3 · Corrección.** Cuando edita estancias, medidas, pintura u ocupación, entonces se recalcula todo al instante como borrador de una nueva versión de origen "revisión"; la versión del cliente no cambia.

**A2.4 · Partidas extra.** Cuando añade una partida del catálogo o una libre (descripción, precio al cliente, pago al pintor), entonces el total y el margen se recalculan.

**A2.5 · Premium.** Dada un área mayor que el umbral, entonces aparece marcado automáticamente; el admin puede marcarlo o desmarcarlo a mano.

**A2.6 · Visita técnica.** Cuando pide visita, asigna a un pintor activo o a sí mismo y fija fecha y hora, entonces el trabajo pasa a "Visita técnica" y el asignado y el cliente reciben aviso.

**A2.7 · Ajuste manual.** Cuando fija el subtotal a mano, entonces debe escribir un motivo; si el margen queda por debajo del mínimo, ve un aviso pero puede confirmar.

**A2.8 · Confirmar precio.** Cuando confirma, entonces se guarda la versión con la copia de precios, el trabajo pasa a "Precio confirmado" con validez de 15 días, la nota del revisor (opcional, visible para el cliente) se guarda y el cliente recibe el email.

**A2.9 · Rechazar.** Cuando rechaza con motivo obligatorio, entonces el trabajo pasa a "Rechazado" y el cliente recibe el email con el motivo.

## Admin: trabajos, pintores y finanzas

**A3.1 · Lista y tablero.** Como admin quiero ver todos los trabajos.

- Entonces puede alternar entre lista paginada y tablero por estado, filtrar por estado, fechas, concelho, pintor, Premium y «Sin protocolo» (P2.3), y buscar por código, nombre o email del cliente.

**A3.2 · Asignar y programar.** Dado un trabajo "Señal pagada", cuando elige un pintor activo cuya zona incluye el concelho y una fecha, entonces se crea una asignación "pendiente" y el pintor recibe el email. Cuando el pintor acepta, el trabajo pasa a "Programado" y el cliente recibe el email. Si rechaza, el admin recibe aviso y puede asignar a otro. Solo puede haber una oferta abierta por trabajo: mientras el pintor no responda, el admin no puede enviar otra, pero puede retirarla (el pintor recibe el aviso y deja de verla) y entonces ofrecerlo de nuevo (decisión de 2026-11-17).

**A3.3 · Cambio de estado manual.** Cuando fuerza una transición permitida (tabla de 5.3) con motivo obligatorio, entonces se aplica con sus efectos y queda en el historial. Las transiciones no permitidas no se ofrecen.

**A3.4 · Cancelar.** Cuando cancela un trabajo antes de "En curso", entonces ve el reembolso calculado y puede elegir reembolso total como excepción, con motivo.

**A3.5 · Historial.** Dado un trabajo, entonces ve la línea de tiempo completa: estados, quién, cuándo, motivo, versiones de cotización, pagos y emails enviados.

**A4.1 · Alta de pintor.** Cuando da de alta un pintor con nombre, NIF, teléfono, email, especialidades, zonas (concelhos), IBAN y notas, entonces se guarda con el IBAN cifrado y se envía la invitación.

**A4.2 · Invitación y activación.** Cuando el pintor abre la invitación (válida 72 h) y fija su contraseña, entonces su cuenta queda activa con rol Pintor. El admin puede reenviar la invitación y desactivar o reactivar pintores; uno desactivado no recibe asignaciones ni puede entrar.

**A4.3 · Documentos.** Cuando sube un documento (identificación, seguro, actividad, certidão de não dívida de Finanças, certidão de não dívida de Segurança Social, contrato u otro) con fecha de caducidad, entonces queda en la ficha; son informativos y no bloquean la activación.

- La ficha muestra «Para estar en regla» (decisión de 2026-11-30): NIF, IBAN, identificación (Cartão de Cidadão o pasaporte), seguro, alta de actividad y las dos certidões. Cada uno aparece como «Al día», «Caduca pronto» (30 días o menos), «Caducado» o «Falta». Es informativa: no bloquea la activación ni las ofertas.
- Un documento sin fecha de caducidad cuenta como al día.

**A4.4 · Ficha del pintor.** Entonces ve sus trabajos, su valoración interna (1 a 5, solo admin) y sus pagos pendientes y pagados.

- También ve las valoraciones de los clientes (C5.9) con la media, y puede **ocultar** un comentario ofensivo y volver a mostrarlo. La nota de un comentario oculto sigue contando en la media. Cada valoración nueva le llega como aviso.

**A5.1 · Panel de finanzas.** Dado un periodo (mes por defecto), entonces ve ingresos sin IVA de trabajos cerrados, material, pagos a pintores, margen bruto, costes de operación, beneficio y la parte de cada socio (50/50).

**A5.2 · Costes de operación.** Cuando registra un coste con fecha, categoría de la lista cerrada, descripción e importe, entonces se suma al periodo. No se pueden añadir costes a un mes cerrado.

**A5.3 · Cierre mensual.** Cuando cierra un mes, entonces sus cifras se congelan y ya no cambian.

**A5.4 · Pagos a pintores.** Dado un trabajo "Cerrado", entonces existe un pago pendiente al pintor por su importe. Cuando el admin lo marca como pagado con referencia de transferencia, entonces el pintor lo ve como pagado.

## Pintor

**P1.1 · Mis trabajos.** Como pintor quiero ver lo que tengo asignado.

- Entonces ve primero las asignaciones por responder y después sus próximos trabajos y visitas por fecha.
- Cada trabajo muestra fecha, concelho, área y lo que va a cobrar. Nunca el precio al cliente ni el margen.

**P1.2 · Responder a una asignación.** Cuando acepta, entonces la asignación queda "aceptada" y el trabajo pasa a "Programado". Cuando rechaza con motivo obligatorio, entonces la asignación queda "rechazada" y el admin recibe aviso. Una asignación sin respuesta en 48 h genera un aviso al admin.

**P1.3 · Detalle.** Dado un trabajo aceptado, entonces ve dirección con enlace al mapa, nombre y teléfono del cliente (según configuración), estancias con áreas y lo que se pinta, pintura y litros por tipo, partidas extra con su pago, notas y fotos del cliente.

**P2.1 · Empezar.** Dado un trabajo "Programado" asignado a él, cuando pulsa "Empezar trabajo", entonces pasa a "En curso". Solo es posible desde el día programado.

**P2.2 · Finalizar.** Dado un trabajo "En curso", cuando sube al menos 3 fotos del resultado y pulsa "Marcar como finalizado", entonces pasa a "Finalizado" y el cliente recibe el email para pagar el resto. Con menos de 3, ve el error.

**P2.3 · Protocolo firmado al empezar y al entregar.** Como pintor quiero dejar constancia firmada de lo acordado y de la conformidad del cliente (decisión de 2026-11-30: papel firmado y foto; obligatorio, pero solo con avisos, nunca bloquea).

- Dado un trabajo con protocolo (generado al aceptar la oferta), cuando está "Programado" o después, entonces puede subir la foto de la firma de inicio (un PDF o hasta cuatro fotos). Desde "En curso", la de entrega. Las dos son independientes y un admin puede marcar cualquiera como «Recibido en persona».
- Cuando pulsa "Empezar trabajo" sin la firma de inicio subida, entonces un diálogo le recuerda descargarla y subirla, y le deja empezar igualmente. Mientras falte, su trabajo muestra una banda ámbar.
- Cuando pulsa "Marcar como finalizado" sin la firma de entrega, entonces el diálogo de confirmación se lo recuerda y le deja terminar.
- Si el trabajo empieza sin la firma de inicio, o termina sin la de entrega, entonces el pintor y los admins reciben un aviso. En Trabajos (A3.1), el filtro «Sin protocolo» y una insignia muestran los trabajos con alguna firma pendiente.
- El cliente ve en su trabajo las fotos o el PDF de las dos firmas cuando están subidas.
- Los trabajos programados a mano por el admin no tienen protocolo y no cuentan como pendientes.

**P2.4 · Pedir valoración.** Dado un trabajo "Cerrado" sin valorar, cuando pulsa «Pedir valoración», entonces comparte el enlace de C5.9 con la hoja de compartir del móvil (WhatsApp, SMS…) o lo copia. Cuando el cliente valora, recibe un aviso.

**P3.1 · Visita técnica.** Dada una visita asignada, cuando registra medidas reales por estancia, marca trabajos extra detectados, sube fotos y escribe observaciones y pulsa Enviar, entonces el trabajo vuelve a "En revisión" con la información visible para el admin, que la usa para la nueva versión de cotización.

**P4.1 · Mis pagos.** Entonces ve el total pendiente y lo pagado en el mes, la lista de pagos pendientes por trabajo y la de pagados con fecha y referencia.

## Soporte

Decisión de 2026-11-30: clientes y pintores reportan errores desde la app; el admin los gestiona como tickets.

**T1.1 · Reportar un problema.** Como cliente o pintor quiero avisar de un error sin salir de la app.

- Cuando pulsa «Reportar un problema» (menú de cuenta), entonces se abre un diálogo con «Qué ha pasado» (10 a 2000 caracteres) y una captura opcional (una imagen, como las fotos del trabajo). La página y el navegador se adjuntan solos.
- Cuando lo envía, entonces se crea un ticket abierto y los admins reciben un aviso.
- Dados 5 tickets en el mismo día (Europe/Lisbon), cuando intenta enviar otro, entonces ve «Has llegado al máximo de 5 reportes por día» (`429 rate_limited`) y no se crea.

**T1.2 · Mis tickets.** Como cliente o pintor quiero seguir lo que reporté.

- Entonces ve en `/{locale}/soporte` sus tickets, los abiertos primero, y en cada uno la conversación con la captura. Puede contestar mientras está abierto.
- Cuando el admin responde, entonces recibe un aviso y un email con la respuesta.

**A6.1 · Tickets.** Como admin quiero atender los reportes.

- Entonces ve en Admin › Tickets las pestañas «Abiertos» y «Cerrados», del más antiguo al más reciente, con quién lo envió (nombre, email y rol), la fecha y la primera línea.
- En el detalle ve la conversación, la captura, la página y el navegador, y puede «Responder», «Cerrar» y «Reabrir». Cuando el usuario contesta, los admins reciben un aviso.

## Sistema

**S1 · Autenticación.**

- Dado un usuario sin sesión, cuando accede a un área protegida, entonces va al login y después vuelve a la página pedida.
- Dados 5 intentos fallidos, entonces la cuenta se bloquea 15 minutos.
- Cuando pide recuperar la contraseña, entonces recibe un enlace válido 2 horas; la respuesta es la misma exista o no el email.
- Dado un rol sin permiso o un recurso ajeno, entonces la API responde 403 o 404 sin revelar si el recurso existe.
- Dado un admin con la verificación en dos pasos activa, cuando da su contraseña correcta, entonces se le pide el código de la app o uno de recuperación, que solo vale una vez; sin código no hay sesión (SEC-08).
- Dado un admin sin la verificación en dos pasos, cuando entra, entonces solo puede configurarla: el resto del área admin responde `403 two_factor_setup_required`. Al activarla ve 10 códigos de recuperación una sola vez.
- Dada una operación sensible del admin (anonimizar una cuenta, restablecer la demo, importar el catálogo, marcar pagado a un pintor o cancelar con reembolso) sin contraseña ni código en los últimos 10 minutos, entonces la API responde `403 reauthentication_required` y la web pide confirmarlo antes de repetirla.
- Una sesión de admin termina 12 horas después del login aunque se use; las de clientes y pintores duran 14 días renovables.

**S2 · Emails.** Cuando ocurre cada evento de la tabla de emails (Integraciones, 5.4), entonces se encola un email en el idioma del destinatario, con reintentos hasta 5 veces, y queda registrado. Un fallo de envío nunca deshace la operación que lo originó.

**S3 · Tareas programadas.**

- Cada día a las 03:00 (Lisboa): los trabajos "Precio confirmado" vencidos pasan a "Expirado" con email al cliente.
- Cada día a las 09:00: recordatorio a los clientes cuyo precio vence en 3 días.
- Cada día: avisos al admin de asignaciones sin respuesta en 48 h y de solicitudes con plazo de revisión vencido.
- Cada lunes: aviso de documentos de pintor que caducan en 30 días.
- Cada noche: borrado de subidas sin confirmar de más de 24 h.

**S4 · Webhooks de Stripe.**

- Dado un evento con firma inválida, entonces se responde 400 y no se procesa.
- Dado un evento ya procesado (mismo ID), entonces se responde 200 sin repetir efectos.
- `payment_intent.succeeded` marca el pago como pagado y aplica la transición ("Señal pagada" o "Cerrado").
- `payment_intent.payment_failed` marca el pago como fallido.
- `charge.refunded` marca el reembolso como completado.
- `charge.dispute.created` avisa al admin.
- Si un pago llega para un trabajo cancelado o expirado, se reembolsa automáticamente y se avisa al admin.
