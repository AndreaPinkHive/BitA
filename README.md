# BitA — Asistente Conversacional de Criptomonedas

Asistente conversacional desarrollado en **LucidBot** para consultar cotizaciones vigentes de Bitcoin (BTC) y Ethereum (ETH), acompañar solicitudes simuladas de compra en pesos colombianos (COP), validar comprobantes mediante pipeline y registrar operaciones verificadas en Google Sheets.

## Enlaces en Vivo (GitHub Pages)
* **Portal Cliente:** `https://andreapinkhive.github.io/BitA/portals/cliente.html`
* **Portal Administrador:** `https://andreapinkhive.github.io/BitA/portals/admin.html`

## Arquitectura y Funcionalidades
* **Agente IA (BitA):** Comprensión de lenguaje natural, agrupación de mensajes consecutivos (buffer de 5 segundos) y ejecución dinámica de herramientas según la intención del usuario.
* **Soporte de Audio (Nota técnica del canal Webchat):** El asistente transcribe y comprende notas de voz y archivos de audio entrantes mediante OpenAI, respondiendo en texto estructurado debido a que el widget de Webchat en esta instancia no dispone de salida nativa de notas de voz dinámicas (funcionalidad reservada para canales como WhatsApp).
* **Cotización y Cálculo en COP:** Consulta en tiempo real a API pública con conversión de divisas y soporte para cantidades decimales/fraccionadas.
* **Gestión de Comprobantes y Pipeline:** Flujo con etapas `Comprobante enviado` y `Comprobante verificado`, notificaciones en tiempo real vía API JSON (`send_content`) al administrador y confirmación automática al cliente.
* **Registro en Google Sheets:** Escritura automatizada al verificar el pago sin registros duplicados.
* **Seguimiento y Escalamiento:** Recordatorios por inactividad adaptados a cada etapa y transferencia a asesor humano con resumen de contexto y pausa automática del bot.

