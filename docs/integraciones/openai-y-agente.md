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

## 4. Nota de Arquitectura y Trazabilidad: Funciones de IA (*Function Calling*) vs. Disparadores de IA

Para garantizar total transparencia en la auditoría técnica del proyecto, se documenta la evolución del diseño de enrutamiento con inteligencia artificial y el comportamiento interno de **LucidBot**:

1. **Decisión de Diseño Inicial (Encapsulamiento en Agente):**
   * Ante la directriz inicial de evitar disparadores convencionales autónomos en favor de una arquitectura controlada por contenido dinámico JSON y flujos explícitos, se centralizó toda la comprensión del lenguaje natural dentro del Agente **`BitA`** (invocado únicamente desde el bloque **`IniciarIA`** del flujo **`Bienvenida`**).
   * Para conectar las decisiones del modelo con los subflujos operativos (`Divisa`, `ConsultaPrecios` y `TransferirHumano`), se implementaron **Funciones de IA (*Function Calling*)** desde el módulo independiente **Centro de IA > Herramientas de IA > Funciones de IA** (`MenuDivisas`, `ConsultarPrecio` y `TransferenciaHumana`).
2. **Comportamiento Interno de LucidBot (Acoplamiento de Herramientas):**
   * Tras precisarse posteriormente que la restricción aplicaba específicamente a *Disparadores de IA*, se constató a nivel de plataforma que **LucidBot** unifica internamente ambos mecanismos: cada *Función de IA* creada en el Centro de IA genera automáticamente un registro de enlace en la vista de disparadores de IA para resolver la llamada a función (*tool_call*) hacia su flujo destino.
3. **Criterio de Estabilidad en Entrega:**
   * A nivel funcional, la arquitectura mantiene el principio de **cero disparadores autónomos globales** interceptando mensajes fuera de contexto; toda ejecución sigue gobernada exclusivamente por el Agente **`BitA`**.
   * Una vez verificada la estabilidad integral de los 15 flujos, las integraciones API y la sincronización en tiempo real entre portales, se optó por conservar la implementación de *Function Calling* sin refactorizaciones tardías que pudieran comprometer la integridad operativa del sistema ya probado.



