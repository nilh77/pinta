/**
 * The legal texts (docs/screens.md, «Pie y páginas legales»), one string per language in simple Markdown: `#` and `##`
 * headings, paragraphs separated by a blank line and `- ` lists. Draft of 2026-11-30 for the partners' adviser to
 * review; the company's address and NIPC come from the footer (Admin › Precios › Empresa). An empty string shows
 * «Texto en preparación» on the page.
 */
export type LegalPage = "termos" | "privacidade" | "cookies";
export type LegalTexts = Record<"pt" | "es" | "en", string>;

export const LEGAL_TEXTS: Record<LegalPage, LegalTexts> = {
  // Termos e condições de utilização e de contratação do serviço.
  termos: {
    pt: `
## 1. Quem somos
A Pinta é um serviço de pintura de interiores e exteriores no distrito de Lisboa, prestado através do site e da app olapinta.pt. A Pinta encontra-se em fase de constituição (NIPC em atribuição); a morada e os restantes dados da empresa constam do rodapé deste site. Contacto: ola@olapinta.pt · +351 936 761 646.

## 2. O serviço
O cliente descreve a sua casa com o construtor do site e recebe uma estimativa imediata. Uma pessoa da Pinta revê o pedido e confirma o preço final, podendo antes propor uma visita técnica. A Pinta contrata e coordena o trabalho; a pintura é executada por pintores profissionais selecionados pela Pinta.

- A estimativa automática é indicativa; só o preço confirmado pela Pinta vincula.
- O serviço cobre os concelhos do distrito de Lisboa indicados no site. Fora dessa zona pode deixar o seu contacto na lista de espera.
- Trabalhos acima do máximo indicado no site exigem orçamento à medida.

## 3. Conta
Para pedir um trabalho precisa de uma conta com dados verdadeiros e um email confirmado. Guarde a sua palavra-passe em segurança; é responsável pelo que for feito com a sua conta. Pode alterar os seus dados e pedir a eliminação da conta na página Conta.

## 4. Preço e validade
Os preços incluem IVA à taxa legal e o material indicado. O preço confirmado é válido durante 15 dias; depois disso, o pedido expira e terá de pedir um preço novo. Se a visita técnica tiver preço, é indicado antes de a marcar.

## 5. Pagamento
- Para reservar o trabalho paga um sinal de 30% do preço confirmado.
- O restante paga-se quando o pintor termina o trabalho.
- Aceitamos cartão, MB WAY e referência Multibanco, processados pela Stripe. A Pinta não guarda os dados do seu cartão.
- Recebe por email o comprovativo de cada pagamento.

## 6. Datas e execução
Depois do sinal, a Pinta atribui um pintor e confirma a data consigo. Deve garantir o acesso à casa na data combinada e informar de qualquer condição que afete o trabalho (humidade, móveis, animais, acessos). Se o estado real da casa for muito diferente do descrito, a Pinta pode rever o preço com o seu acordo antes de continuar.

## 7. Cancelamento e reembolso
Pode cancelar o trabalho na app antes de ele começar.

- Sem data marcada, ou com 7 ou mais dias de antecedência: devolvemos 100% do sinal.
- Com menos de 7 dias de antecedência: devolvemos 50% do sinal.
- Depois de o trabalho começar já não é possível cancelar.

Os reembolsos são feitos pelo mesmo meio de pagamento. A Pinta pode cancelar um trabalho por motivo justificado; nesse caso devolve o sinal na totalidade.

## 8. Direito de livre resolução
Nos contratos celebrados à distância, o consumidor tem 14 dias para resolver o contrato sem indicar motivo. Se pedir que o trabalho comece dentro desse prazo e ele ficar concluído, perde esse direito; se o resolver depois de o trabalho ter começado, paga a parte já prestada. Para exercer o direito, escreva para ola@olapinta.pt.

## 9. Garantia e reclamações
O trabalho beneficia da garantia prevista na lei portuguesa para os consumidores. Se encontrar um defeito, contacte-nos por ola@olapinta.pt ou pela página Suporte, com fotografias, e combinamos a reparação. Pode também usar o Livro de Reclamações eletrónico (ligação no rodapé).

## 10. Avaliações
No fim do trabalho pode avaliar o serviço. As avaliações devem ser verdadeiras e respeitosas; a Pinta pode remover conteúdos ofensivos ou que revelem dados de terceiros.

## 11. Responsabilidade
A Pinta responde pelo trabalho contratado nos termos da lei. Não responde por danos causados por informação falsa ou incompleta do cliente, nem por defeitos preexistentes das superfícies que não pudessem ser detetados.

## 12. Resolução de litígios
Em caso de litígio de consumo, pode recorrer ao CACCL, Centro de Arbitragem de Conflitos de Consumo de Lisboa (www.centroarbitragemlisboa.pt), ou a outra entidade de resolução alternativa de litígios listada no Portal do Consumidor (www.consumidor.gov.pt). Aplica-se a lei portuguesa.

## 13. Alterações
Podemos atualizar estes termos. A versão em vigor é sempre a publicada nesta página; as alterações não afetam trabalhos com preço já confirmado. Em caso de divergência entre idiomas, prevalece a versão em português.
`,
    es: `
## 1. Quiénes somos
Pinta es un servicio de pintura de interiores y exteriores en el distrito de Lisboa, prestado a través de la web y la app olapinta.pt. Pinta está en fase de constitución (NIPC en asignación); la dirección y el resto de datos de la empresa figuran en el pie de esta web. Contacto: ola@olapinta.pt · +351 936 761 646.

## 2. El servicio
El cliente describe su casa con el constructor de la web y recibe una estimación inmediata. Una persona de Pinta revisa la solicitud y confirma el precio final, y puede proponer antes una visita técnica. Pinta contrata y coordina el trabajo; la pintura la ejecutan pintores profesionales seleccionados por Pinta.

- La estimación automática es orientativa; solo vincula el precio confirmado por Pinta.
- El servicio cubre los concelhos del distrito de Lisboa indicados en la web. Fuera de esa zona puede dejar su contacto en la lista de espera.
- Los trabajos por encima del máximo indicado en la web requieren un presupuesto a medida.

## 3. Cuenta
Para pedir un trabajo necesita una cuenta con datos verdaderos y un email confirmado. Guarde su contraseña de forma segura; es responsable de lo que se haga con su cuenta. Puede cambiar sus datos y pedir la eliminación de la cuenta en la página Cuenta.

## 4. Precio y validez
Los precios incluyen el IVA al tipo legal y el material indicado. El precio confirmado es válido durante 15 días; después, la solicitud caduca y tendrá que pedir un precio nuevo. Si la visita técnica tiene precio, se indica antes de concertarla.

## 5. Pago
- Para reservar el trabajo paga una señal del 30% del precio confirmado.
- El resto se paga cuando el pintor termina el trabajo.
- Aceptamos tarjeta, MB WAY y referencia Multibanco, procesados por Stripe. Pinta no guarda los datos de su tarjeta.
- Recibe por email el justificante de cada pago.

## 6. Fechas y ejecución
Tras la señal, Pinta asigna un pintor y confirma la fecha con usted. Debe garantizar el acceso a la vivienda en la fecha acordada e informar de cualquier condición que afecte al trabajo (humedad, muebles, animales, accesos). Si el estado real de la vivienda es muy distinto del descrito, Pinta puede revisar el precio, con su acuerdo, antes de continuar.

## 7. Cancelación y reembolso
Puede cancelar el trabajo en la app antes de que empiece.

- Sin fecha programada, o con 7 días o más de antelación: devolvemos el 100% de la señal.
- Con menos de 7 días de antelación: devolvemos el 50% de la señal.
- Una vez empezado el trabajo ya no se puede cancelar.

Los reembolsos se hacen por el mismo medio de pago. Pinta puede cancelar un trabajo por motivo justificado; en ese caso devuelve la señal íntegra.

## 8. Derecho de desistimiento
En los contratos a distancia, el consumidor tiene 14 días para desistir sin indicar motivo. Si pide que el trabajo empiece dentro de ese plazo y queda terminado, pierde ese derecho; si desiste después de que el trabajo haya empezado, paga la parte ya prestada. Para ejercerlo, escriba a ola@olapinta.pt.

## 9. Garantía y reclamaciones
El trabajo tiene la garantía que prevé la ley portuguesa para los consumidores. Si encuentra un defecto, contáctenos en ola@olapinta.pt o desde la página Soporte, con fotografías, y acordamos la reparación. También puede usar el Livro de Reclamações electrónico (enlace en el pie).

## 10. Valoraciones
Al terminar el trabajo puede valorar el servicio. Las valoraciones deben ser veraces y respetuosas; Pinta puede retirar contenidos ofensivos o que revelen datos de terceros.

## 11. Responsabilidad
Pinta responde del trabajo contratado conforme a la ley. No responde de daños causados por información falsa o incompleta del cliente, ni de defectos previos de las superficies que no pudieran detectarse.

## 12. Resolución de litigios
En caso de litigio de consumo, puede acudir al CACCL, Centro de Arbitragem de Conflitos de Consumo de Lisboa (www.centroarbitragemlisboa.pt), o a otra entidad de resolución alternativa de litigios del Portal do Consumidor (www.consumidor.gov.pt). Se aplica la ley portuguesa.

## 13. Cambios
Podemos actualizar estos términos. La versión vigente es siempre la publicada en esta página; los cambios no afectan a trabajos con precio ya confirmado. Si hay diferencias entre idiomas, prevalece la versión en portugués.
`,
    en: `
## 1. Who we are
Pinta is an interior and exterior painting service in the Lisbon district, provided through the olapinta.pt website and app. Pinta is being incorporated (company number pending); the address and other company details are in this site's footer. Contact: ola@olapinta.pt · +351 936 761 646.

## 2. The service
You describe your home with the site's builder and get an instant estimate. A person from Pinta reviews the request and confirms the final price, and may first suggest a site visit. Pinta contracts and coordinates the job; the painting is done by professional painters selected by Pinta.

- The automatic estimate is a guide; only the price confirmed by Pinta is binding.
- The service covers the municipalities of the Lisbon district listed on the site. Outside that area you can join the waiting list.
- Jobs above the maximum shown on the site need a custom quote.

## 3. Account
To request a job you need an account with true details and a confirmed email. Keep your password safe; you are responsible for what is done with your account. You can change your details and ask to delete the account on the Account page.

## 4. Price and validity
Prices include VAT at the legal rate and the stated materials. A confirmed price is valid for 15 days; after that the request expires and you need to ask for a new price. If a site visit has a price, it is shown before it is booked.

## 5. Payment
- To book the job you pay a 30% deposit of the confirmed price.
- The rest is paid when the painter finishes the job.
- We accept card, MB WAY and Multibanco reference, processed by Stripe. Pinta does not store your card details.
- You get a receipt by email for each payment.

## 6. Dates and the work
After the deposit, Pinta assigns a painter and confirms the date with you. You must give access to the home on the agreed date and tell us about anything that affects the job (damp, furniture, pets, access). If the home's real condition is very different from the description, Pinta may revise the price, with your agreement, before going on.

## 7. Cancellation and refunds
You can cancel the job in the app before it starts.

- With no date booked, or 7 or more days before: we refund 100% of the deposit.
- Less than 7 days before: we refund 50% of the deposit.
- Once the job has started it can no longer be cancelled.

Refunds go back to the same payment method. Pinta may cancel a job for a justified reason; in that case it refunds the whole deposit.

## 8. Right of withdrawal
For distance contracts, consumers have 14 days to withdraw without giving a reason. If you ask for the work to start within that period and it is completed, you lose that right; if you withdraw after the work has started, you pay for the part already done. To withdraw, write to ola@olapinta.pt.

## 9. Warranty and complaints
The work has the warranty that Portuguese consumer law provides. If you find a defect, contact us at ola@olapinta.pt or through the Support page, with photos, and we will arrange the repair. You can also use the electronic Livro de Reclamações (link in the footer).

## 10. Reviews
At the end of the job you can review the service. Reviews must be truthful and respectful; Pinta may remove offensive content or content that reveals other people's data.

## 11. Liability
Pinta is liable for the contracted work as the law provides. It is not liable for damage caused by false or incomplete information from the client, or for pre-existing defects of surfaces that could not be detected.

## 12. Disputes
For a consumer dispute you can go to CACCL, the Lisbon Consumer Arbitration Centre (www.centroarbitragemlisboa.pt), or another alternative dispute resolution body listed on the Portal do Consumidor (www.consumidor.gov.pt). Portuguese law applies.

## 13. Changes
We may update these terms. The version in force is always the one on this page; changes do not affect jobs whose price is already confirmed. If the languages differ, the Portuguese version prevails.
`,
  },
  // Política de privacidade (RGPD): responsável, finalidades, bases legais, prazos, direitos e contacto.
  privacidade: {
    pt: `
## 1. Responsável
O responsável pelo tratamento dos seus dados é a Pinta (em constituição, NIPC em atribuição), com os dados indicados no rodapé deste site. Contacto para questões de privacidade: ola@olapinta.pt · +351 936 761 646. A Pinta não nomeou encarregado de proteção de dados, por não ser obrigatória.

## 2. Que dados tratamos
- Conta: nome, email, telefone, idioma e palavra-passe (guardada cifrada, nunca em texto).
- Pedido e trabalho: morada da casa, divisões e medidas, fotografias que envia, datas, notas e histórico do trabalho.
- Faturação: NIF e nome da empresa, se pedir fatura.
- Pagamentos: montantes, estado e referências. Os dados do cartão são tratados apenas pela Stripe.
- Comunicações: emails enviados, avisos da app, pedidos de suporte e as capturas que anexar, avaliações.
- Dados técnicos: registos de acesso e de segurança (incluindo o endereço IP) e, se ativar as notificações, o identificador do seu dispositivo.
- Estatísticas de visitas, sem cookies: páginas vistas, país, tipo de dispositivo e site de onde chegou. O endereço IP não é guardado e não se identifica quem visita.

## 3. Para que os usamos e com que fundamento
- Preparar o preço, executar o trabalho, receber pagamentos e dar suporte: execução do contrato e diligências pré-contratuais.
- Emitir faturas e guardar a contabilidade: obrigação legal.
- Proteger a conta e o site, prevenir fraude e resolver litígios: interesse legítimo da Pinta.
- Contar as visitas e melhorar o site: interesse legítimo da Pinta.
- Enviar novidades e promoções por email e notificações push: consentimento, que pode retirar a qualquer momento.

O preço automático é apenas uma estimativa; o preço final é sempre confirmado por uma pessoa. Não tomamos decisões só automatizadas com efeitos jurídicos sobre si.

## 4. Quem recebe os dados
- O pintor atribuído ao seu trabalho: nome, morada, fotografias e, se a Pinta o permitir, o telefone, apenas para fazer o trabalho.
- Prestadores que tratam dados por conta da Pinta: Stripe (pagamentos), Railway (alojamento do site e da base de dados), Resend (envio de emails), Cloudflare (rede e domínio), os serviços de notificações do seu navegador e, se entrar com a sua conta Google, a Google.
- Autoridades, quando a lei o exigir.

Alguns destes prestadores podem tratar dados fora do Espaço Económico Europeu; nesse caso, com as garantias do RGPD, como as cláusulas contratuais-tipo da Comissão Europeia. Não vendemos dados a ninguém.

## 5. Durante quanto tempo
- Conta: enquanto estiver ativa. Se pedir a eliminação, os dados pessoais são anonimizados.
- Pedidos, fotografias e histórico de um trabalho: 2 anos depois de o trabalho fechar.
- Faturas e registos contabilísticos: 10 anos, por obrigação legal.
- Avisos lidos na app: 90 dias. Fotografias enviadas sem concluir o pedido: 24 horas.
- Registos técnicos: o tempo necessário para a segurança do serviço.

## 6. Os seus direitos
Pode pedir acesso, retificação, eliminação, limitação, portabilidade e oposição ao tratamento dos seus dados, e retirar um consentimento sem afetar o tratamento anterior. Muitos dados pode alterá-los na página Conta, onde também pode pedir a eliminação da conta. Para o resto, escreva para ola@olapinta.pt; respondemos no prazo de um mês. Pode ainda apresentar queixa à CNPD, Comissão Nacional de Proteção de Dados (www.cnpd.pt).

## 7. Segurança
Usamos ligações cifradas, palavras-passe cifradas, fotografias privadas acessíveis só por ligações temporárias, verificação em dois passos nas contas de administração e acessos limitados por função.

## 8. Menores
O serviço destina-se a maiores de 18 anos.

## 9. Alterações
Podemos atualizar esta política. A versão em vigor é a publicada nesta página; se a alteração for relevante, avisamos por email.
`,
    es: `
## 1. Responsable
El responsable del tratamiento de sus datos es Pinta (en constitución, NIPC en asignación), con los datos indicados en el pie de esta web. Contacto para cuestiones de privacidad: ola@olapinta.pt · +351 936 761 646. Pinta no ha nombrado delegado de protección de datos, porque no es obligatorio.

## 2. Qué datos tratamos
- Cuenta: nombre, email, teléfono, idioma y contraseña (guardada cifrada, nunca en texto).
- Solicitud y trabajo: dirección de la vivienda, estancias y medidas, fotografías que envía, fechas, notas e historial del trabajo.
- Facturación: NIF y nombre de la empresa, si pide factura.
- Pagos: importes, estado y referencias. Los datos de la tarjeta solo los trata Stripe.
- Comunicaciones: emails enviados, avisos de la app, solicitudes de soporte y las capturas que adjunte, valoraciones.
- Datos técnicos: registros de acceso y de seguridad (incluida la dirección IP) y, si activa las notificaciones, el identificador de su dispositivo.
- Estadísticas de visitas, sin cookies: páginas vistas, país, tipo de dispositivo y web desde la que llegó. La dirección IP no se guarda y no se identifica a quien visita.

## 3. Para qué los usamos y con qué base
- Preparar el precio, ejecutar el trabajo, cobrar y dar soporte: ejecución del contrato y medidas precontractuales.
- Emitir facturas y llevar la contabilidad: obligación legal.
- Proteger la cuenta y la web, prevenir el fraude y resolver litigios: interés legítimo de Pinta.
- Contar las visitas y mejorar la web: interés legítimo de Pinta.
- Enviar novedades y promociones por email y notificaciones push: consentimiento, que puede retirar cuando quiera.

El precio automático es solo una estimación; el precio final lo confirma siempre una persona. No tomamos decisiones únicamente automatizadas con efectos jurídicos sobre usted.

## 4. Quién recibe los datos
- El pintor asignado a su trabajo: nombre, dirección, fotografías y, si Pinta lo permite, el teléfono, solo para hacer el trabajo.
- Proveedores que tratan datos por cuenta de Pinta: Stripe (pagos), Railway (alojamiento de la web y de la base de datos), Resend (envío de emails), Cloudflare (red y dominio), los servicios de notificaciones de su navegador y, si entra con su cuenta de Google, Google.
- Autoridades, cuando la ley lo exija.

Algunos de estos proveedores pueden tratar datos fuera del Espacio Económico Europeo; en ese caso, con las garantías del RGPD, como las cláusulas contractuales tipo de la Comisión Europea. No vendemos datos a nadie.

## 5. Durante cuánto tiempo
- Cuenta: mientras esté activa. Si pide la eliminación, sus datos personales se anonimizan.
- Solicitudes, fotografías e historial de un trabajo: 2 años después de cerrar el trabajo.
- Facturas y registros contables: 10 años, por obligación legal.
- Avisos leídos en la app: 90 días. Fotografías subidas sin terminar la solicitud: 24 horas.
- Registros técnicos: el tiempo necesario para la seguridad del servicio.

## 6. Sus derechos
Puede pedir el acceso, la rectificación, la supresión, la limitación, la portabilidad y la oposición al tratamiento de sus datos, y retirar un consentimiento sin que afecte al tratamiento anterior. Muchos datos puede cambiarlos en la página Cuenta, donde también puede pedir la eliminación de la cuenta. Para lo demás, escriba a ola@olapinta.pt; respondemos en el plazo de un mes. También puede reclamar ante la CNPD, Comissão Nacional de Proteção de Dados (www.cnpd.pt).

## 7. Seguridad
Usamos conexiones cifradas, contraseñas cifradas, fotografías privadas accesibles solo mediante enlaces temporales, verificación en dos pasos en las cuentas de administración y accesos limitados por función.

## 8. Menores
El servicio está dirigido a mayores de 18 años.

## 9. Cambios
Podemos actualizar esta política. La versión vigente es la publicada en esta página; si el cambio es relevante, avisamos por email.
`,
    en: `
## 1. Controller
The controller of your data is Pinta (being incorporated, company number pending), with the details shown in this site's footer. Privacy contact: ola@olapinta.pt · +351 936 761 646. Pinta has not appointed a data protection officer, as it is not required to.

## 2. What data we process
- Account: name, email, phone, language and password (stored hashed, never as text).
- Request and job: the home's address, rooms and measurements, photos you send, dates, notes and the job's history.
- Invoicing: tax number and company name, if you ask for an invoice.
- Payments: amounts, status and references. Card details are handled only by Stripe.
- Communications: emails sent, in-app notices, support requests and the screenshots you attach, reviews.
- Technical data: access and security logs (including the IP address) and, if you turn on notifications, your device's identifier.
- Visit statistics, without cookies: pages viewed, country, device type and the site you came from. The IP address is not stored and visitors are not identified.

## 3. Why we use it and on what basis
- Pricing, doing the job, taking payments and support: performance of the contract and pre-contract steps.
- Issuing invoices and keeping the accounts: legal obligation.
- Protecting the account and the site, preventing fraud and handling disputes: Pinta's legitimate interest.
- Counting visits and improving the site: Pinta's legitimate interest.
- Sending news and offers by email and push notifications: consent, which you can withdraw at any time.

The automatic price is only an estimate; the final price is always confirmed by a person. We do not make solely automated decisions with legal effects on you.

## 4. Who receives the data
- The painter assigned to your job: name, address, photos and, if Pinta allows it, your phone, only to do the job.
- Providers that process data on Pinta's behalf: Stripe (payments), Railway (hosting of the site and database), Resend (sending emails), Cloudflare (network and domain), your browser's notification services and, if you sign in with your Google account, Google.
- Authorities, when the law requires it.

Some of these providers may process data outside the European Economic Area; in that case, with the GDPR safeguards, such as the European Commission's standard contractual clauses. We do not sell data to anyone.

## 5. How long we keep it
- Account: while it is active. If you ask for deletion, your personal data is anonymised.
- A job's requests, photos and history: 2 years after the job is closed.
- Invoices and accounting records: 10 years, as the law requires.
- Read in-app notices: 90 days. Photos uploaded without finishing the request: 24 hours.
- Technical logs: as long as the service's security needs.

## 6. Your rights
You can ask for access, rectification, erasure, restriction, portability and to object to the processing of your data, and withdraw consent without affecting earlier processing. You can change much of your data on the Account page, where you can also ask to delete the account. For anything else, write to ola@olapinta.pt; we answer within one month. You can also complain to the CNPD, the Portuguese data protection authority (www.cnpd.pt).

## 7. Security
We use encrypted connections, hashed passwords, private photos reachable only through temporary links, two-step verification on administration accounts and access limited by role.

## 8. Children
The service is for people aged 18 or over.

## 9. Changes
We may update this policy. The version in force is the one on this page; if a change is significant, we let you know by email.
`,
  },
  // Política de cookies: as que usa o site e para que servem.
  cookies: {
    pt: `
## O que usamos
A Pinta usa apenas cookies e armazenamento técnicos, necessários para o site funcionar. Não usamos cookies de publicidade nem de análise, e não seguimos a sua navegação noutros sites. Por isso não pedimos consentimento: mostramos apenas um aviso informativo.

Para contar as visitas usamos o Umami, alojado pela própria Pinta, que funciona sem cookies e sem guardar o endereço IP.

## Cookies da Pinta
- pinta.session: mantém a sua sessão iniciada. Dura 14 dias, renovados com o uso (12 horas nas contas de administração).
- pinta.2fa: guarda o passo pendente do início de sessão em dois passos. Dura 5 minutos.
- pinta.antiforgery: protege os formulários contra pedidos falsificados. Dura até fechar o navegador.
- NEXT_LOCALE: lembra o idioma escolhido. Dura 1 ano.
- pinta_cookie_notice: lembra que já viu este aviso. Dura 1 ano.

## Armazenamento no seu dispositivo
O navegador guarda localmente o tema escolhido (claro ou escuro), o rascunho da cotação que está a preparar e se dispensou o convite para ativar notificações. Estes dados não saem do seu dispositivo.

## Cookies de terceiros
Na página de pagamento, a Stripe pode colocar cookies próprios para processar o pagamento e prevenir fraude. Se entrar com a sua conta Google, a Google usa os seus próprios cookies no seu site. Consulte as políticas da Stripe e da Google.

## Como os gerir
Pode apagar ou bloquear cookies nas definições do seu navegador. Se bloquear os cookies da Pinta, não conseguirá iniciar sessão nem pedir trabalhos. Dúvidas: ola@olapinta.pt.
`,
    es: `
## Qué usamos
Pinta usa solo cookies y almacenamiento técnicos, necesarios para que la web funcione. No usamos cookies de publicidad ni de análisis, y no seguimos su navegación en otras webs. Por eso no pedimos consentimiento: solo mostramos un aviso informativo.

Para contar las visitas usamos Umami, alojado por la propia Pinta, que funciona sin cookies y sin guardar la dirección IP.

## Cookies de Pinta
- pinta.session: mantiene su sesión iniciada. Dura 14 días, que se renuevan con el uso (12 horas en las cuentas de administración).
- pinta.2fa: guarda el paso pendiente del inicio de sesión en dos pasos. Dura 5 minutos.
- pinta.antiforgery: protege los formularios contra peticiones falsificadas. Dura hasta cerrar el navegador.
- NEXT_LOCALE: recuerda el idioma elegido. Dura 1 año.
- pinta_cookie_notice: recuerda que ya vio este aviso. Dura 1 año.

## Almacenamiento en su dispositivo
El navegador guarda localmente el tema elegido (claro u oscuro), el borrador de la cotización que está preparando y si descartó la invitación a activar notificaciones. Estos datos no salen de su dispositivo.

## Cookies de terceros
En la página de pago, Stripe puede poner sus propias cookies para procesar el pago y prevenir el fraude. Si entra con su cuenta de Google, Google usa sus propias cookies en su web. Consulte las políticas de Stripe y de Google.

## Cómo gestionarlas
Puede borrar o bloquear cookies en los ajustes de su navegador. Si bloquea las cookies de Pinta, no podrá iniciar sesión ni pedir trabajos. Dudas: ola@olapinta.pt.
`,
    en: `
## What we use
Pinta uses only technical cookies and storage, needed for the site to work. We do not use advertising or analytics cookies, and we do not track you on other sites. That is why we do not ask for consent: we only show an information notice.

To count visits we use Umami, hosted by Pinta itself, which works without cookies and without storing the IP address.

## Pinta's cookies
- pinta.session: keeps you signed in. Lasts 14 days, renewed as you use the site (12 hours for administration accounts).
- pinta.2fa: keeps the pending step of a two-step sign-in. Lasts 5 minutes.
- pinta.antiforgery: protects forms against forged requests. Lasts until you close the browser.
- NEXT_LOCALE: remembers the language you chose. Lasts 1 year.
- pinta_cookie_notice: remembers that you have seen this notice. Lasts 1 year.

## Storage on your device
Your browser keeps locally the theme you chose (light or dark), the draft of the quote you are preparing and whether you dismissed the invitation to turn on notifications. This data does not leave your device.

## Third-party cookies
On the payment page, Stripe may set its own cookies to process the payment and prevent fraud. If you sign in with your Google account, Google uses its own cookies on its site. See Stripe's and Google's policies.

## Managing them
You can delete or block cookies in your browser settings. If you block Pinta's cookies, you will not be able to sign in or request jobs. Questions: ola@olapinta.pt.
`,
  },
};
