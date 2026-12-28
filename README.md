<div align="center">

# ✦ `lyric-island`

**A floating lyrics island for Windows, as a [BetterLyrics](https://github.com/jayfunc/BetterLyrics) plugin.**  
*Una isla flotante de letras para Windows, como plugin de BetterLyrics.*

![Status](https://img.shields.io/badge/Status-Beta-orange?style=flat-square)
![BetterLyrics](https://img.shields.io/badge/BetterLyrics-1.3.565%2B-7c3aed?style=flat-square)
![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011-0969da?style=flat-square)
![License](https://img.shields.io/badge/License-GPL--3.0-2ea44f?style=flat-square)

[🇬🇧 English](#english) · [🇪🇸 Español](#espanol) · [⬇️ Download / Descargar](https://github.com/synakuno/lyric-island/releases/latest) · [📱 Android](#android)

</div>

---
<a name="english"></a>

## 🇬🇧 English

<div align="center">

![Demo](docs/en/demo.gif)

<sub>The song, lyrics, artists, and cover art in the animation and screenshots are entirely fictional.</sub>

</div>

Lyric Island shows the lyrics of whatever is playing in a floating island that is always visible and never takes space from your windows. BetterLyrics handles the lyrics, song, and position; the island displays them.

> ⚠️ **Unofficial beta project.** It is not affiliated with BetterLyrics or Apple, and it has been tested on very few computers.

### ✨ Features

- **🎤 Syllable-by-syllable karaoke**, with a lift effect while singing and a glow on long notes.
- **🌐 Romaji and translation** next to the original lyrics, when the file includes them or BetterLyrics generates them.
- **👥 Voices and duets:** each singer gets a side and a color. Backing vocals and simultaneous voices appear below, in a smaller size.
- **🎛️ Controls on hover:** play, pause, change song, seek, and adjust the volume with the mouse wheel.
- **⏱️ Apple Music support:** seek within the song, plus optional higher-precision sync.
- **🖥️ Notch or pill shape**, with adjustable size, monitor, and position. Hides when paused and when apps are in full screen.
- **🌍 10 languages:** English, Spanish, Japanese, Simplified and Traditional Chinese, French, Italian, Russian, German, and Korean. It follows the language of BetterLyrics, or you can choose one in the settings.

| Lyrics | Duet |
| :---: | :---: |
| ![Lyrics](docs/en/normal.png) | ![Duet](docs/en/duet.png) |
| **Backing vocals** | **Pill shape** |
| ![Backing vocals](docs/en/chorus.png) | ![Pill](docs/en/pill.png) |
| **Controls** | **Quick settings** |
| ![Controls](docs/en/controls.png) | ![Settings](docs/en/settings.png) |

<sub>Screenshots rendered with the island's own drawing engine. Fonts may differ on your computer.</sub>

<a name="android"></a>

### 📱 Want to use it on Android?

<div align="center">

<a href="https://github.com/synakuno/AirLyrics-Plus"><img src="https://raw.githubusercontent.com/synakuno/AirLyrics-Plus/main/docs/plus/demo-card-en.gif" width="480" alt="The AirLyrics+ card on Android, with a duet, playback controls, and a swipe that puts it away" /></a>

</div>

**[AirLyrics+](https://github.com/synakuno/AirLyrics-Plus)** brings the island to your phone. It is an unofficial edition of [AirLyrics](https://github.com/AirLyrics/AirLyrics), the floating lyrics app by AndSi-327, with a card based on Lyric Island:

- **The same karaoke** over any app: lift, glow, duets, second voices, romaji, and translation.
- **Touch controls:** tap to pause, change song, or seek, and swipe up to put the card away.
- **Lyrics on the lock screen**, also in the Samsung Now Bar.
- **Classic mode**, with the original AirLyrics floating window and its fonts, colors, and animations.

It finds the lyrics by itself, so it needs neither BetterLyrics nor a computer. It is free, open source, and works on Android 8.0 or later with a 64-bit ARM processor.

[⬇️ Download AirLyrics+](https://github.com/synakuno/AirLyrics-Plus/releases/latest) · [See everything it includes](https://github.com/synakuno/AirLyrics-Plus#english)

### 📥 Installation

1. You need **Windows 10 or 11** and **BetterLyrics 1.3.565 or later**.
2. Download the `.blp` file from the [latest release](https://github.com/synakuno/lyric-island/releases/latest).
3. In BetterLyrics, open **Settings > Plugins** and install the file. The app restarts by itself.

### 🖱️ Usage

- **Hover over the island** to open the controls.
- **Right-click or use the three dots** for quick settings, which also link to BetterLyrics' song and lyrics window.
- All other options are in the plugin's settings inside BetterLyrics.

### 📝 `.ttml` lyrics

It works with any lyrics BetterLyrics loads, but syllable-synced `.ttml` files look best. Any of these will place a second voice below the main one:

- Backing vocals marked with `ttm:role="x-bg"`.
- A line fully in parentheses that plays at the same time as another.
- Two lines by different singers (`ttm:agent`) that overlap for much of the verse.

If you want lyrics with Spanish translations, I keep an archive at [`ttml-archive-es`](https://github.com/synakuno/ttml-archive-es).

### ⚠️ Known limitations

- The island reads internal BetterLyrics data that is not part of its official plugin SDK. **A BetterLyrics update may break it** until it is adapted.
- Seeking and precise sync in Apple Music rely on Windows accessibility over its window, so an Apple Music update can affect them too. Precise sync needs the window not to be minimized.

### 🔒 Privacy

The plugin makes no network connections and collects no data.

### 🐛 Bugs and suggestions

Open an [Issue](https://github.com/synakuno/lyric-island/issues) with your BetterLyrics version, the player you use and, for lyrics problems, the song and timestamp. This is a personal project, maintained as time allows. Translation fixes are welcome too.

---
<a name="espanol"></a>

## 🇪🇸 Español

<div align="center">

![Demostración](docs/es/demo.gif)

<sub>La canción, la letra, los artistas y la portada de la animación y las capturas son totalmente ficticios.</sub>

</div>

Lyric Island muestra la letra de lo que suena en una isla flotante, siempre visible y sin quitar espacio a tus ventanas. La letra, la canción y la posición las gestiona BetterLyrics; la isla se encarga de enseñarlas.

> ⚠️ **Proyecto no oficial y en beta.** No está afiliado a BetterLyrics ni a Apple, y se ha probado en muy pocos equipos.

### ✨ Qué hace

- **🎤 Karaoke sílaba a sílaba**, con elevación al cantar y brillo en las notas largas.
- **🌐 Romaji y traducción** junto a la letra original, si el archivo los incluye o BetterLyrics los genera.
- **👥 Voces y dúos:** cada cantante tiene su lado y su color. Los coros y las voces que suenan a la vez salen debajo, en más pequeño.
- **🎛️ Controles al pasar el ratón:** reproducir, pausar, cambiar de canción, saltar a otro punto y volumen con la rueda.
- **⏱️ Compatible con Apple Music:** permite saltar a otro punto de la canción y ofrece una sincronía más precisa (opcional).
- **🖥️ Notch o píldora**, con tamaño, monitor y posición ajustables. Se oculta en pausa y con aplicaciones a pantalla completa.
- **🌍 10 idiomas:** español, inglés, japonés, chino simplificado y tradicional, francés, italiano, ruso, alemán y coreano. Sigue el idioma de BetterLyrics o puedes elegir uno en los ajustes.

| Letra normal | Dúo |
| :---: | :---: |
| ![Letra](docs/es/normal.png) | ![Dúo](docs/es/duet.png) |
| **Coro de fondo** | **Forma de píldora** |
| ![Coro](docs/es/chorus.png) | ![Píldora](docs/es/pill.png) |
| **Controles** | **Ajustes rápidos** |
| ![Controles](docs/es/controls.png) | ![Ajustes](docs/es/settings.png) |

<sub>Capturas generadas con el propio motor de dibujo de la isla. En tu equipo, la fuente puede variar.</sub>

<a name="android-es"></a>

### 📱 ¿Quieres usarlo en Android?

<div align="center">

<a href="https://github.com/synakuno/AirLyrics-Plus"><img src="https://raw.githubusercontent.com/synakuno/AirLyrics-Plus/main/docs/plus/demo-card-es.gif" width="480" alt="La tarjeta de AirLyrics+ en Android, con un dúo, los controles de reproducción y un gesto que la recoge" /></a>

</div>

**[AirLyrics+](https://github.com/synakuno/AirLyrics-Plus)** lleva la isla al móvil. Es una edición no oficial de [AirLyrics](https://github.com/AirLyrics/AirLyrics), la app de letras flotantes de AndSi-327, con una tarjeta basada en Lyric Island:

- **El mismo karaoke** encima de cualquier app: elevación, brillo, dúos, segundas voces, romaji y traducción.
- **Controles táctiles:** toca para pausar, cambiar de canción o saltar a otro punto, y desliza hacia arriba para recoger la tarjeta.
- **Letra en la pantalla de bloqueo**, también en la Now Bar de Samsung.
- **Modo clásico**, con la ventana flotante del AirLyrics original y sus fuentes, colores y animaciones.

Busca la letra por su cuenta, así que no necesita BetterLyrics ni un ordenador. Es gratis, de código abierto y funciona en Android 8.0 o posterior con procesador ARM de 64 bits.

[⬇️ Descargar AirLyrics+](https://github.com/synakuno/AirLyrics-Plus/releases/latest) · [Ver todo lo que incluye](https://github.com/synakuno/AirLyrics-Plus#espanol)

### 📥 Instalación

1. Necesitas **Windows 10 u 11** y **BetterLyrics 1.3.565 o posterior**.
2. Descarga el archivo `.blp` de la [última versión](https://github.com/synakuno/lyric-island/releases/latest).
3. En BetterLyrics, abre **Configuración > Complementos** e instala el archivo. La aplicación se reinicia sola.

### 🖱️ Uso

- **Pasa el ratón por encima** para abrir los controles.
- **Clic derecho o los tres puntos** para los ajustes rápidos. Desde ahí también se abre la ventana «Canción y letras» de BetterLyrics.
- El resto de opciones están en los ajustes del plugin, dentro de BetterLyrics.

### 📝 Letras `.ttml`

Funciona con cualquier letra que cargue BetterLyrics, pero luce más con archivos `.ttml` sincronizados por sílabas. Para que una segunda voz salga debajo de la principal, sirve cualquiera de estas opciones:

- Un coro marcado con `ttm:role="x-bg"`.
- Una línea entera entre paréntesis que suene a la vez que otra.
- Dos líneas de cantantes distintos (`ttm:agent`) que se solapen durante buena parte del verso.

Si buscas letras con traducción al castellano, tengo un archivo en [`ttml-archive-es`](https://github.com/synakuno/ttml-archive-es).

### ⚠️ Limitaciones conocidas

- La isla lee datos internos de BetterLyrics que no forman parte de su kit oficial para plugins. **Una actualización de BetterLyrics puede hacer que deje de funcionar** hasta que se adapte.
- El salto y la sincronía precisa en Apple Music usan la accesibilidad de Windows sobre su ventana, por lo que una actualización de Apple Music también puede afectarles. La sincronía precisa necesita la ventana sin minimizar.

### 🔒 Privacidad

El plugin no se conecta a Internet ni recopila datos.

### 🐛 Errores y sugerencias

Abre un [Issue](https://github.com/synakuno/lyric-island/issues) con tu versión de BetterLyrics, el reproductor que usas y, si es un problema con una letra, la canción y el minuto. Es un proyecto personal: lo mantengo cuando puedo. También se agradecen correcciones de las traducciones.

---

## 🛠️ Build / Compilar

With the .NET 10 SDK / Con el SDK de .NET 10:

```sh
dotnet build BetterLyrics.Plugins.PostProcessor.LyricIsland -c Release
```

The `.blp` is a ZIP with `BetterLyrics.Plugins.PostProcessor.LyricIsland.dll` at its root. / El `.blp` es un ZIP con ese `.dll` en la raíz.

## 🙏 Credits / Créditos

- **[BetterLyrics](https://github.com/jayfunc/BetterLyrics)** — jayfunc (GPL-3.0). The app and SDK this plugin runs on. / Aplicación y SDK sobre los que funciona este plugin.
- **[DynamicRust](https://github.com/AndrewQng/DynamicRust)** — AndrewQng (GPL-3.0). Reference for reading and moving Apple Music's progress bar. / Referencia para leer y mover la barra de Apple Music.
- **[AMSMTCFix](https://github.com/steedsha/AMSMTCFix)** — steedsha (MIT). Reference on Apple Music's media controls on Windows. / Referencia sobre los controles multimedia de Apple Music en Windows.
- **[oyenza-studio](https://github.com/lucacadalora/oyenza-studio)** — lucacadalora. Reference for seeking in Apple Music. / Referencia para el salto en Apple Music.
- The island concept is inspired by Apple's Dynamic Island. / La idea de la isla se inspira en la Dynamic Island de Apple.

## ⚖️ License / Licencia

[GPL-3.0](LICENSE) © 2026 synakuno
