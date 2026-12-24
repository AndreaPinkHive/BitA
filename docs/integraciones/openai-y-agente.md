# Integración con OpenAI y Arquitectura del Agente IA (`BitA`)

Este documento detalla la configuración técnica de la integración con **OpenAI ChatGPT** dentro de **LucidBot**, el diseño e ingeniería del *System Prompt* del agente **BitA**, el procesamiento de entradas de voz en el canal Webchat y el funcionamiento interno de las **Funciones de IA (*Function Calling*)** vinculadas a los flujos operativos deterministas.

---

## 1. Conexión con OpenAI y Configuración de Canal (`Ajustes > Integraciones`)

Para dotar al asistente de comprensión del lenguaje natural y capacidad de enrutamiento inteligente sin perder control sobre los flujos transaccionales, se configuró la integración nativa con **OpenAI ChatGPT** en **Ajustes > Integraciones** bajo una estrategia de control híbrido:

### A. Parámetros de Integración Configurados
1. **Autenticación con API Key de OpenAI:** Conectada directamente en el módulo **OpenAI ChatGPT** de LucidBot para habilitar el motor de razonamiento conversacional y la invocación de herramientas (*Tool Calling*).
2. **Respuesta Automática con IA (`Desactivada`):**
   * **Decisión técnica:** Se mantuvo apagado el interruptor global de *Respuesta Automática con IA*.
   * **Justificación:** Si este interruptor estuviera encendido a nivel de cuenta, OpenAI interceptaría indistintamente cualquier mensaje inicial antes de evaluar reglas de entrada. Al mantenerlo desactivado, se garantiza que:
     * Los clientes que ingresan por `cliente.html` entren primero al flujo determinista **`Bienvenida`** para capturar su nombre inicial antes de pasar el control al agente **`BitA`**.
     * La consola administrativa (`admin.html`, inicializada con el punto de entrada `admin`) entre directamente al flujo **`VincularAdmin`** sin ser interceptada ni desviada por la IA.
3. **Transcribir mensajes de voz (`Activada`):**
   * **Funcionamiento:** Habilita el motor de transcripción automática (*Speech-to-Text* / Whisper de OpenAI) a nivel de plataforma. Cuando el cliente envía una nota de voz o adjunta un archivo de audio en el Webchat, LucidBot convierte el audio a texto plano antes de ejecutar cualquier automatización o paso de IA.
   * **Nota técnica sobre el canal Webchat (Entrada multimodal vs. Salida en texto):** Aunque el sistema comprende y procesa audios entrantes con total precisión (disparando cotizaciones, compras o transferencias a humano desde mensajes hablados), las respuestas del agente se entregan en texto claro y estructurado. Esto responde a una limitación propia de la instancia de Webchat utilizada, la cual no dispone del componente de reproducción nativa de notas de voz dinámicas salientes (funcionalidad reservada para canales como WhatsApp Business o Messenger), evitando así exponer cargas útiles JSON crudas en la interfaz del navegador.

![Configuración OpenAI en LucidBot](../assets/integracion-openai-config.png)

---

## 2. Diseño e Ingeniería del Agente `BitA` (`Centro de IA > Agentes de IA`)

El agente **BitA** es invocado explícitamente desde el bloque **`IniciarIA`** del flujo **`Bienvenida`**. Su función no es actuar como un chatbot generalista de conversación abierta, sino operar como un **orquestador comercial orientado a objetivos** que interpreta la intención del visitante y lo encauza de inmediato hacia el subflujo operativo adecuado.

### A. Estructura y Reglas del Mensaje del Sistema (*System Prompt*)
El comportamiento de **BitA** está delimitado por un *System Prompt* diseñado para eliminar ambigüedades, prevenir alucinaciones financieras y evitar bloqueos conversacionales:

1. **Definición de Rol y Dominio:**
   * Se establece su identidad como asistente virtual de una plataforma en Colombia especializada exclusivamente en consultar cotizaciones vigentes y acompañar solicitudes simuladas de compra de **Bitcoin (`BTC`)** y **Ethereum (`ETH`)**.
2. **Regla 1 — Enrutamiento Inmediato a Cotización / Compra (`MenuDivisas`):**
   * Si el usuario pregunta cuánto cuesta `BTC` o `ETH`, solicita ver cotizaciones o expresa intención de comprar, **BitA** debe ejecutar inmediatamente la herramienta **`MenuDivisas`** para guiarlo a elegir la moneda (`USD`, `COP`, `EUR`) y continuar el proceso.
   * *Control de seguridad:* Se prohíbe explícitamente que el modelo responda que no puede ayudar con la compra o que invente precios estáticos fuera de las APIs conectadas.
3. **Regla 2 — Escalamiento Contextual a Asesor Humano (`TransferenciaHumana`):**
   * Si el cliente solicita hablar con una persona/asesor, manifiesta frustración o plantea una situación fuera del alcance automatizado, el agente invoca **`TransferenciaHumana`** completando dinámicamente el parámetro **`motivoTransferencia`** con un resumen conciso de lo conversado hasta ese momento, e informa al usuario que será atendido en breve.
4. **Regla 3 — Estilo y Manejo del Saludo Inicial:**
   * Se exige comunicación amable, directa y clara en español.
   * **Continuidad sin fricción:** Dado que en `Bienvenida` el usuario ingresa inicialmente su nombre, si el visitante responde únicamente su nombre sin formular una pregunta adicional, el prompt instruye a **BitA** a saludarlo brevemente por su nombre y disparar de inmediato **`MenuDivisas`** para llevarlo al flujo principal sin dejar la conversación en punto muerto.

![Prompt del Agente BitA](../assets/agente-bita-prompt.png)

---

## 3. Herramientas de IA (*Function Calling*) y Conexión con Flujos

En **Centro de IA > Herramientas de IA > Funciones de IA**, se definieron y asociaron al agente **BitA** las herramientas que permiten traducir intenciones en lenguaje natural (o voz transcrita) hacia la ejecución de flujos deterministas en LucidBot:

| Nombre de la Función | Tipo / Alcance | Flujo Destino | Parámetros Dinámicos | Condición de Activación |
| :--- | :--- | :--- | :--- | :--- |
| **`MenuDivisas`** | Función de IA personalizada | **`Divisa`** | Ninguno | Saludo inicial con solo nombre, consultas de precios de `BTC`/`ETH` o intención de compra. |
| **`TransferenciaHumana`** | Función de IA personalizada | **`TransferirHumano`** | **`motivoTransferencia`** (string generado por la IA con el resumen del caso) | Solicitud explícita de asesor humano, frustración o caso no resuelto por el bot. |
| **`ConsultarPrecio`** | Función de IA personalizada | **`ConsultaPrecios`** | Divisa / Activo | Registrada en el catálogo de herramientas para consultas directas de mercado. |
| **`Image Reader` / `Document Reader`** | Herramientas nativas de visión/lectura | Contexto del agente | Archivo adjunto | Habilitadas en el agente como soporte auxiliar de lectura documental. |

![Herramientas de IA de BitA](../assets/agente-bita-herramientas.png)

---

## 4. Aclaración Arquitectónica: Funciones de IA (*Function Calling*) vs. Disparadores de IA (*AI Triggers*)

Para garantizar total claridad técnica durante la auditoría de la plataforma, se documenta explícitamente cómo gestiona **LucidBot** el registro interno de las herramientas de un agente frente a los disparadores autónomos:

1. **Restricción de la Prueba:** Las especificaciones técnicas del proyecto prohíben el uso de **Disparadores de IA (*AI Triggers*)** autónomos que intercepten mensajes de forma global antes de los flujos, exigiendo que la orquestación se realice de manera controlada.
2. **Comportamiento Interno de LucidBot al Registrar Funciones de IA:** En la arquitectura de LucidBot (UChat), cada vez que se crea una **Función de IA** dentro de **Centro de IA > Herramientas de IA > Funciones de IA** y se vincula a un agente (`BitA`), la plataforma genera automáticamente un registro de enlace en la vista de disparadores de IA para mapear qué flujo debe ejecutarse cuando el modelo de OpenAI devuelve una llamada a función (*tool_call*).
3. **Verificación de Cumplimiento:**
   * En este proyecto **no existe ningún Disparador de IA autónomo** escuchando mensajes entrantes por fuera del agente.
   * Toda la lógica de IA está encapsulada exclusivamente dentro del agente **`BitA`**, el cual solo se activa cuando el flujo **`Bienvenida`** alcanza el bloque **`IniciarIA`**.
   * Las 3 entradas visibles (`MenuDivisas`, `TransferenciaHumana` y `ConsultarPrecio`) corresponden únicamente a los enlaces técnicos generados automáticamente por LucidBot para soportar las **Funciones de IA (*Function Calling*)** invocadas por **`BitA`**.
