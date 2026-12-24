# BitA — Asistente Conversacional de Criptomonedas

Asistente conversacional desarrollado en **LucidBot** para consultar cotizaciones vigentes de Bitcoin (BTC) y Ethereum (ETH), acompañar solicitudes simuladas de compra en pesos colombianos (COP), validar comprobantes mediante pipeline y registrar operaciones verificadas en Google Sheets.

# BitA — Asistente Conversacional de Criptomonedas

> [!IMPORTANT]
> **💡 LECTURA RECOMENDADA ANTES DE PROBAR — Arquitectura Dual-Portal (`cliente.html` + `admin.html`):**
> Ante la ausencia de un canal de WhatsApp Business para recibir notificaciones salientes en entorno de pruebas, este proyecto resuelve la comunicación cliente–asesor en tiempo real mediante **dos portales web sincronizados** a través de la API REST de LucidBot (`?ref=admin` + `send_content`).

> ## Enlaces en Vivo (GitHub Pages)
* **Portal Cliente:** `https://andreapinkhive.github.io/BitA/portals/cliente.html`
* **Portal Administrador:** `https://andreapinkhive.github.io/BitA/portals/admin.html`

> 👉 **[Lee aquí la explicación técnica completa del hallazgo (`docs/arquitectura/dual-portal.md`)](./docs/arquitectura/dual-portal.md)**

---
> [!NOTE]
> **ℹ️ Nota Técnica para Auditoría — Funciones de IA (`BitA`) vs. Disparadores de IA:**
> En cumplimiento estricto de las reglas del proyecto, **no se utilizan Disparadores de IA (*AI Triggers*) autónomos**; toda la inteligencia artificial opera controlada dentro del Agente **`BitA`** (invocado desde el flujo `Bienvenida`). Las 3 entradas que LucidBot muestra en la vista de disparadores de IA (`MenuDivisas`, `TransferenciaHumana` y `ConsultarPrecio`) corresponden únicamente al enlace técnico que la plataforma genera de forma automática al registrar **Funciones de IA (*Function Calling*)** cada vez que se crea una **Función de IA** dentro de **Centro de IA > Herramientas de IA > Funciones de IA** y se vincula a un agente (`BitA`).
> No se está usando inteligencia artificial externa para que haga el trabajo de BitA, BitA está entendiendo la intención del usuario gracias a la IA.
> 👉 **[Ver explicación detallada en `docs/integraciones/openai-y-agente.md`](./docs/integraciones/openai-y-agente.md)**

> [!TIP]
> **Orden recomendado para probar en vivo:** Abre primero el **Portal Administrador** en una pestaña normal (para vincular dinámicamente la sesión del asesor en `{{IdAdminActivo}}`) y luego abre el **Portal Cliente** en una ventana de incógnito.

---

## 📚 Índice de Documentación Técnica

### Arquitectura del Sistema
* **[Arquitectura Dual-Portal (`dual-portal.md`)](./docs/arquitectura/dual-portal.md):** Explicación técnica detallada de la emulación multicanal cliente–asesor en tiempo real sin WhatsApp (`cliente.html` + `admin.html`).
* **[Flujos y Agente IA (`flujos-y-agente.md`)](./docs/arquitectura/flujos-y-agente.md):** Diagrama general end-to-end y documentación paso a paso de los 15 flujos modulares en LucidBot.

### Integraciones y Automatización
* **[OpenAI y Agente `BitA` (`openai-y-agente.md`)](./docs/integraciones/openai-y-agente.md):** Configuración de OpenAI, *System Prompt*, transcripción de audio entrante en Webchat y aclaración técnica sobre Funciones de IA vs. Disparadores de IA.
* **[APIs Externas e Internas (`apis.md`)](./docs/integraciones/apis.md):** Integración encadenada con **CoinGecko**, **`upper_case`**, **CurrencyFreaks** y consumo de la API REST de **LucidBot** (`/send_content` con `omnichannel`).
* **[Pipeline y Google Sheets (`pipeline-y-sheets.md`)](./docs/integraciones/pipeline-y-sheets.md):** Gestión de etapas CRM, desencadenador de arrastre manual en Kanban y registro idempotente sin duplicados en Google Sheets.

### Calidad y Decisiones Técnicas
* **[Pruebas y Decisiones (`pruebas-y-decisiones.md`)](./docs/calidad/pruebas-y-decisiones.md):** Matriz de pruebas funcionales E2E verificadas y justificación de decisiones de UX y arquitectura.

## Arquitectura y Funcionalidades
* **Agente IA (BitA):** Comprensión de lenguaje natural, agrupación de mensajes consecutivos (buffer de 5 segundos) y ejecución dinámica de herramientas según la intención del usuario.
* **Soporte de Audio (Nota técnica del canal Webchat):** El asistente transcribe y comprende notas de voz y archivos de audio entrantes mediante OpenAI, respondiendo en texto estructurado debido a que el widget de Webchat en esta instancia no dispone de salida nativa de notas de voz dinámicas (funcionalidad reservada para canales como WhatsApp).
* **Cotización y Cálculo en COP:** Consulta en tiempo real a API pública con conversión de divisas y soporte para cantidades decimales/fraccionadas.
* **Gestión de Comprobantes y Pipeline:** Flujo con etapas `Comprobante enviado` y `Comprobante verificado`, notificaciones en tiempo real vía API JSON (`send_content`) al administrador y confirmación automática al cliente.
* **Registro en Google Sheets:** Escritura automatizada al verificar el pago sin registros duplicados.
* **Seguimiento y Escalamiento:** Recordatorios por inactividad adaptados a cada etapa y transferencia a asesor humano con resumen de contexto y pausa automática del bot.

