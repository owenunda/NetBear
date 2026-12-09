# NetBear en Microsoft Store

Textos listos para copiar en Partner Center. Hay versión en español y en inglés: agrega los dos idiomas en "Store listings".

## URLs

| Campo | Valor |
|---|---|
| Privacy policy URL | https://owenunda.github.io/NetBear/privacidad/ (EN: https://owenunda.github.io/NetBear/en/privacy/) |
| Support contact info | https://owenunda.github.io/NetBear/soporte/ (EN: https://owenunda.github.io/NetBear/en/support/) |
| Website | https://owenunda.github.io/NetBear/ |

Las URLs funcionan cuando el workflow `pages` publique `site/` (ver "Antes de enviar").

## Propiedades

- **Categoría:** Utilities & tools. Subcategoría, si la pide: Network tools
- **¿Accede, recopila o transmite información personal?** No. Igual pon la URL de privacidad, porque la Store la exige a casi todas las apps
- **Clasificación por edad (cuestionario IARC):** sin interacción entre usuarios, sin compras, sin ubicación, sin contenido generado por usuarios. Debería salir 3+ / Everyone
- **Precio:** gratis
- **Requisitos del sistema:** Windows 10 versión 1809 o posterior, x64

---

## Español

**Nombre:** NetBear

**Descripción corta** (hasta 100 caracteres, se muestra arriba en Windows 11):
> Un oso en pixel art en la bandeja de Windows que corre según tu internet, CPU, RAM o GPU.

**Descripción:**
> NetBear es un oso en pixel art que vive junto al reloj de Windows y te muestra cómo va tu equipo sin abrir nada.
>
> • Elige qué lo mueve: internet, CPU, RAM o GPU. Mientras más uso, más rápido corre.
> • Se queda quieto, y de vez en cuando parpadea, cuando casi no hay actividad.
> • En modo internet hiberna cuando no hay conexión.
> • Pasa el mouse por encima para ver el valor actual: descarga y subida, o el porcentaje de uso.
>
> No tiene ventanas, cuentas ni anuncios. Es un solo ícono con un menú corto: qué mide el oso, idioma (español o inglés), iniciar con Windows, ver el proyecto en GitHub y salir. Se adapta solo a la barra de tareas clara u oscura.
>
> NetBear no envía datos a ningún servidor. Solo lee los contadores de tu equipo (red, procesador, memoria y GPU), en memoria. Es gratis y de código abierto (licencia MIT).

**Características del producto** (una por línea, hasta 20):
- Oso animado en la bandeja del sistema
- El oso corre según internet, CPU, RAM o GPU, a tu elección
- Valor actual al pasar el mouse
- En español o inglés
- Hiberna cuando no hay conexión
- Ignora adaptadores virtuales como Hyper-V, WSL y VPN
- Se adapta al tema claro u oscuro de la barra de tareas
- Opción para iniciar con Windows
- No recopila ni envía datos
- Gratis y de código abierto

**Palabras clave** (hasta 7): velocidad de internet, monitor de red, uso de CPU, uso de RAM, uso de GPU, bandeja del sistema, mascota

**Novedades en esta versión:** Ahora el oso puede correr según el uso de CPU, RAM o GPU, además de internet. Nuevo selector de idioma: español o inglés.

---

## English

**Name:** NetBear

**Short description:**
> A pixel-art bear in the Windows system tray that runs with your internet, CPU, RAM or GPU.

**Description:**
> NetBear is a pixel-art bear that lives next to the Windows clock and shows how your PC is doing without opening anything.
>
> • Pick what drives it: internet, CPU, RAM or GPU. The busier it gets, the faster it runs.
> • It stands still, blinking now and then, when there's barely any activity.
> • In internet mode it hibernates when you're offline.
> • Hover over it to see the current value: download and upload speed, or usage percentage.
>
> No windows, no accounts, no ads. Just one icon with a short menu: what the bear tracks, language (English or Spanish), start with Windows, view the project on GitHub, and exit. It adapts to a light or dark taskbar on its own.
>
> NetBear sends no data to any server. It only reads your device's counters (network, processor, memory and GPU), in memory. Free and open source (MIT license).

**Product features:**
- Animated bear in the system tray
- The bear runs with your internet, CPU, RAM or GPU, your choice
- Current value on hover
- English or Spanish
- Hibernates when you're offline
- Ignores virtual adapters such as Hyper-V, WSL and VPNs
- Matches a light or dark taskbar
- Optional start with Windows
- Collects and sends no data
- Free and open source

**Search terms:** internet speed, network monitor, CPU usage, RAM usage, GPU usage, system tray, desktop pet

**What's new in this version:** The bear can now run with your CPU, RAM or GPU usage, not just internet. New language option: English or Spanish.

---

## Imágenes que pide la Store

- **Capturas de pantalla:** al menos 1, mínimo 1366×768. Buenas ideas: la barra de tareas con el oso corriendo y el tooltip, el menú del clic derecho, el oso hibernando. La simulación de la web también sirve de base
- **Logo de la Store (box art 1:1):** ya está en `brand/logo/store/` (`netbear-store-1080.png`, `netbear-store-2160.png` y `netbear-300.png` con fondo transparente)

## Antes de enviar

1. **Publica la web.** En GitHub ve a Settings › Pages y en "Source" elige **GitHub Actions**. Después haz push a `main` y el workflow `pages` la publica.
2. **Elige cómo empaquetar.** Esta es la decisión importante:
   - **MSIX (recomendado):** la Store firma el paquete gratis, así que no hace falta comprar un certificado y desaparece el aviso de SmartScreen. Hay que crear un paquete MSIX con el `.exe` (con el *MSIX Packaging Tool* de Microsoft o un proyecto de empaquetado). Ojo: dentro de MSIX la clave `HKCU\...\Run` no funciona, y el autoarranque se hace con una `StartupTask` en el manifiesto.
   - **EXE (el `NetBearSetup.exe` de Inno Setup):** la Store exige que el instalador esté **firmado con un certificado de una CA reconocida** y alojado en una URL HTTPS fija por versión (sirve la de GitHub Releases). También pide un parámetro de instalación silenciosa, que en Inno es `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART`. Como hoy el instalador no está firmado, este camino necesita comprar un certificado.
