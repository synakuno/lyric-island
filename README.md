<div align="center">

<img src="docs/banner.png" width="900" alt="Lyric Island. Your music's lyrics, always in sight. La letra de tu música, siempre a la vista." />

**A floating karaoke lyrics island for Windows, as a [BetterLyrics](https://github.com/jayfunc/BetterLyrics) plugin.**  
*Una isla flotante con la letra en karaoke para Windows, como plugin de BetterLyrics.*

![Windows](https://img.shields.io/badge/Windows-10%20%2F%2011-0969da?style=flat-square)
![BetterLyrics](https://img.shields.io/badge/BetterLyrics-1.3.565%2B-7c3aed?style=flat-square)
[![Version](https://img.shields.io/github/v/release/synakuno/lyric-island?style=flat-square&label=Version&color=ffb054)](https://github.com/synakuno/lyric-island/releases/latest)
![Status](https://img.shields.io/badge/Status-Beta-orange?style=flat-square)
![Languages](https://img.shields.io/badge/Languages-10-c4708c?style=flat-square)
![License](https://img.shields.io/badge/License-GPL--3.0-2ea44f?style=flat-square)

[🇬🇧 English](#english) · [🇪🇸 Español](#espanol) · [⬇️ Download / Descargar](https://github.com/synakuno/lyric-island/releases/latest) · [⚓ Lyric Harbor](https://github.com/synakuno/lyric-harbor) · [📱 Android](#android)

<sub>The song, lyrics, artists, and cover art in the pictures are entirely fictional. · La canción, la letra, los artistas y la portada de las imágenes son ficticios.</sub>

</div>

---
<a name="english"></a>

## 🇬🇧 English

Lyric Island shows the lyrics of whatever is playing in a floating island that stays in sight and never takes space from your windows. [BetterLyrics](https://github.com/jayfunc/BetterLyrics) finds the lyrics and follows the song; the island displays them.

<div align="center">

<img src="docs/en/demo.gif" width="720" alt="The island: syllables appear as they are sung, two voices overlap, the mouse opens the controls, and the island folds into a small tab and comes back" />

</div>

> ⚠️ **Unofficial beta project.** It is not affiliated with BetterLyrics or Apple, and it has been tested on a small group of computers.

**Contents:** [New in 0.10.0](#new) · [Features](#features) · [Pictures](#pictures) · [More lyrics](#harbor) · [Android](#android) · [Installation](#installation) · [Usage](#usage) · [Lyrics early or late](#sync) · [`.ttml` lyrics](#ttml) · [Limitations](#limitations) · [Privacy](#privacy) · [Bugs and suggestions](#bugs) · [Building](#building) · [Credits](#credits)

<a name="new"></a>

### 🆕 New in 0.10.0

<table>
<tr>
<td width="50%" valign="top">

**🈂️ Romaji by syllables**<br />
Each part goes with the characters it reads, and appears and lights up as it is sung.

</td>
<td width="50%" valign="top">

**🎨 Background from the cover art**<br />
The island can take the blurred colors of the album instead of staying black.

</td>
</tr>
<tr>
<td valign="top">

**🫥 Out of the way when you want**<br />
Fold it into a small tab, use the mini mode, hide it in silences, or choose the apps it is shown with.

</td>
<td valign="top">

**⏱️ Simpler sync**<br />
It follows the BetterLyrics clock, corrects the usual delay of Apple Music, and lets you adjust a single song.

</td>
</tr>
</table>

Everything that has changed is in the [notes of the release](https://github.com/synakuno/lyric-island/releases/latest).

<a name="features"></a>

### ✨ Features

**🎤 Karaoke**
- Syllables appear as they are sung, rise slightly, and glow on long notes. Each effect can be turned off.

**🌐 Romaji and translation**
- They are shown when the lyrics include them or BetterLyrics generates them.
- The romaji goes above or below the Japanese, by syllables or in a row of its own.
- Chinese translations that some sources add on their own are removed, unless the island is in Chinese. A switch keeps them.

**👥 Voices and duets**
- Each singer gets a side and a color, and their name appears when the voice changes.
- Backing vocals and simultaneous voices go below, in a smaller size.

**🎛️ Controls**
- Play, pause, change song, and seek from the island. With it open, the mouse wheel changes the Windows volume.
- Seeking also works in Apple Music.

**🖥️ Made to fit your screen**
- Notch or pill shape, with adjustable size, width, position, monitor, opacity, and fonts.
- Mini mode, with a single line.
- It can hide when paused, in silences, with full-screen apps, or depending on the app in use.

**🌍 10 languages**
- English, Spanish, Japanese, Korean, French, German, Italian, Russian, and Simplified and Traditional Chinese. It follows the language of BetterLyrics, or the one you choose.

<a name="pictures"></a>

### 📸 Pictures

| Romaji by syllables | Background from the cover art |
| :---: | :---: |
| ![Lyrics with romaji by syllables](docs/en/normal.png) | ![Island with the colors of the cover art](docs/en/cover.png) |
| **Duet** | **Backing vocals** |
| ![Two voices at the same time](docs/en/duet.png) | ![Backing vocals below the main line](docs/en/chorus.png) |
| **Pill shape** | **Mini mode** |
| ![Pill shape with the whole line visible](docs/en/pill.png) | ![A single line](docs/en/mini.png) |
| **Controls** | **Quick settings** |
| ![Open island with the controls](docs/en/controls.png) | ![Quick settings](docs/en/settings.png) |

<sub>Pictures made with the island's own drawing engine. Fonts may differ on your computer.</sub>

<a name="harbor"></a>

### ⚓ Want better lyrics?

<div align="center">

<a href="https://github.com/synakuno/lyric-harbor"><img src="https://raw.githubusercontent.com/synakuno/lyric-harbor/main/docs/combine-en.png" width="640" alt="Lyric Harbor puts together the words of one source, the romaji of another, and the translation of a third" /></a>

</div>

**[Lyric Harbor](https://github.com/synakuno/lyric-harbor)** is my other BetterLyrics plugin. It looks for the lyrics in several sources at once and puts the best of each together: the words and timing of one, with the romaji and translation of others. It finds them and the island displays them, but each works without the other.

[⬇️ Download Lyric Harbor](https://github.com/synakuno/lyric-harbor/releases/latest) · [See everything it includes](https://github.com/synakuno/lyric-harbor#english)

<a name="android"></a>

### 📱 Want to use it on Android?

<div align="center">

<a href="https://github.com/synakuno/AirLyrics-Plus"><img src="https://raw.githubusercontent.com/synakuno/AirLyrics-Plus/main/docs/plus/demo-card-en.gif" width="480" alt="The AirLyrics+ card on Android, with a duet, playback controls, and a swipe that puts it away" /></a>

</div>

**[AirLyrics+](https://github.com/synakuno/AirLyrics-Plus)** brings the island to your phone. It is an unofficial edition of [AirLyrics](https://github.com/AirLyrics/AirLyrics), the floating lyrics app by AndSi-327, with a card based on Lyric Island:

- **The same karaoke** over any app: lift, glow, duets, second voices, romaji by syllables, and translation.
- **Touch controls:** tap to pause, change song, or seek, and swipe up to put the card away.
- **Lyrics on the lock screen**, also in the Samsung Now Bar.
- **Classic mode**, with the original AirLyrics floating window and its fonts, colors, and animations.

It finds the lyrics by itself, so it needs neither BetterLyrics nor a computer. It is free, open source, and works on Android 8.0 or later with a 64-bit ARM processor.

[⬇️ Download AirLyrics+](https://github.com/synakuno/AirLyrics-Plus/releases/latest) · [See everything it includes](https://github.com/synakuno/AirLyrics-Plus#english)

<a name="installation"></a>

### 📥 Installation

1. You need **Windows 10 or 11** and **BetterLyrics 1.3.565 or later**.
2. Download the `.blp` file from the [latest release](https://github.com/synakuno/lyric-island/releases/latest).
3. In BetterLyrics, open **Settings > Plugins**, install the file, and confirm. The app restarts by itself.

**To update,** install the new file over the old one. Your settings are kept. From 0.10.0 on, the island tells you once when there is a new version and leaves a button in the quick settings that opens its download page.

<a name="usage"></a>

### 🖱️ Usage

| I want to… | How |
| :--- | :--- |
| Open the controls | Hover over the island. It can also open on click. |
| Open the quick settings | Right-click, or the three dots |
| Fold the island | The **⌃** arrow, or drag it up |
| Bring it back | Click the small tab |
| Change the volume | Mouse wheel, with the island open |
| Look for other lyrics for the song | Quick settings > **Song & lyrics**, which opens that BetterLyrics window |
| Fix lyrics that are early or late | Quick settings > **Offset** |
| Choose the apps it is shown with | Plugin settings > **Apps it is shown with** |

All other options are in the plugin's settings, inside BetterLyrics.

<a name="sync"></a>

### ⏱️ Are the lyrics early or late?

The island uses the same clock and offset as BetterLyrics, so both should go together.

- **A single song:** in the quick settings, choose **This song** and use **−** and **+**. It is saved in BetterLyrics, so its windows are corrected too.
- **All songs:** choose **All songs**. This one only moves the island.
- **Apple Music:** it tells Windows its position late. BetterLyrics compensates for 1000 ms from the start, but about 1500 ms is usually needed. If you have not changed that number, the island uses 1500 ms by itself and tells you once. **Apply to BetterLyrics** sets it in its windows too.

If you have set another offset, it is always respected. The correction can be turned off with **Correct the delay of Apple Music**, in the plugin's settings.

<a name="ttml"></a>

### 📝 `.ttml` lyrics

It works with any lyrics BetterLyrics loads, but syllable-synced `.ttml` files look best. Any of these will place a second voice below the main one:

- Backing vocals marked with `ttm:role="x-bg"`.
- A line fully in parentheses that plays at the same time as another.
- Two lines by different singers (`ttm:agent`) that overlap for much of the verse.

If you want lyrics with Spanish translations, I keep an archive at [`ttml-archive-es`](https://github.com/synakuno/ttml-archive-es). [Lyric Harbor](#harbor) loads it by itself.

<a name="limitations"></a>

### ⚠️ Known limitations

- The island reads internal BetterLyrics data that is not part of its official plugin SDK. **A BetterLyrics update may break it** until it is adapted.
- Seeking in Apple Music relies on Windows accessibility over its window, so an Apple Music update can affect it too.
- At the start of a song, Apple Music can take a couple of seconds to give its real position. The lyrics may jump once until it does, in BetterLyrics as well.
- The romaji is placed over its characters by calculation. With unusual readings, some part may land next to its place.

<a name="privacy"></a>

### 🔒 Privacy

The plugin collects no data. Its only connection is to GitHub, once a day and when BetterLyrics starts, to see whether there is a new version. It sends nothing about you or your music, and **Notify about new versions**, in the plugin's settings, turns it off.

To show or hide the island by app, it only checks the name of the program in use, on your computer.

<a name="bugs"></a>

### 🐛 Bugs and suggestions

Open an [Issue](https://github.com/synakuno/lyric-island/issues) with your BetterLyrics version, the player you use and, for lyrics problems, the song and timestamp. This is a personal project, maintained as time allows. Translation fixes are welcome too.

---
<a name="espanol"></a>

## 🇪🇸 Español

Lyric Island muestra la letra de lo que suena en una isla flotante, siempre a la vista y sin quitar espacio a tus ventanas. [BetterLyrics](https://github.com/jayfunc/BetterLyrics) busca la letra y sigue la canción; la isla se encarga de enseñarla.

<div align="center">

<img src="docs/es/demo.gif" width="720" alt="La isla: las sílabas aparecen al cantarse, dos voces se solapan, el ratón abre los controles y la isla se recoge en una pestaña y vuelve" />

</div>

> ⚠️ **Proyecto no oficial y en beta.** No está afiliado a BetterLyrics ni a Apple, y se ha probado en un grupo reducido de equipos.

**Contenido:** [Novedades de la 0.10.0](#novedades) · [Qué hace](#funciones) · [Imágenes](#imagenes) · [Más letras](#harbor-es) · [Android](#android-es) · [Instalación](#instalacion) · [Uso](#uso) · [Letra adelantada o atrasada](#desfase) · [Letras `.ttml`](#ttml-es) · [Limitaciones](#limitaciones) · [Privacidad](#privacidad) · [Errores y sugerencias](#errores) · [Compilar](#building) · [Créditos](#credits)

<a name="novedades"></a>

### 🆕 Novedades de la 0.10.0

<table>
<tr>
<td width="50%" valign="top">

**🈂️ Romaji por sílabas**<br />
Cada parte va junto a los caracteres que lee, y aparece y se ilumina al cantarse.

</td>
<td width="50%" valign="top">

**🎨 Fondo de la carátula**<br />
La isla puede coger los colores del disco, desenfocados, en vez de quedarse en negro.

</td>
</tr>
<tr>
<td valign="top">

**🫥 Se aparta cuando quieras**<br />
Recógela en una pestaña, usa el modo mini, ocúltala en los silencios o elige con qué aplicaciones se ve.

</td>
<td valign="top">

**⏱️ Sincronía más sencilla**<br />
Sigue el reloj de BetterLyrics, corrige el retraso habitual de Apple Music y permite ajustar una sola canción.

</td>
</tr>
</table>

Todos los cambios están en las [notas de la versión](https://github.com/synakuno/lyric-island/releases/latest).

<a name="funciones"></a>

### ✨ Qué hace

**🎤 Karaoke**
- Las sílabas aparecen al cantarse, suben un poco y brillan en las notas largas. Cada efecto se puede quitar.

**🌐 Romaji y traducción**
- Se muestran si la letra los incluye o BetterLyrics los genera.
- El romaji va encima o debajo del japonés, por sílabas o en una fila aparte.
- Las traducciones al chino que algunas fuentes añaden por su cuenta se quitan, salvo que uses la isla en chino. Un interruptor permite conservarlas.

**👥 Voces y dúos**
- Cada cantante tiene su lado y su color, y su nombre sale al cambiar de voz.
- Los coros y las voces que suenan a la vez van debajo, en más pequeño.

**🎛️ Controles**
- Reproduce, pausa, cambia de canción y salta a otro punto desde la isla. Con ella abierta, la rueda del ratón cambia el volumen de Windows.
- El salto también funciona en Apple Music.

**🖥️ A la medida de tu pantalla**
- Forma de notch o de píldora, con tamaño, anchura, posición, monitor, opacidad y fuentes ajustables.
- Modo mini, con una sola línea.
- Se puede ocultar en pausa, en los silencios, con aplicaciones a pantalla completa o según el programa que estés usando.

**🌍 10 idiomas**
- Español, inglés, japonés, coreano, francés, alemán, italiano, ruso y chino simplificado y tradicional. Sigue el idioma de BetterLyrics o el que elijas.

<a name="imagenes"></a>

### 📸 Imágenes

| Romaji por sílabas | Fondo de la carátula |
| :---: | :---: |
| ![Letra con el romaji por sílabas](docs/es/normal.png) | ![Isla con los colores de la carátula](docs/es/cover.png) |
| **Dúo** | **Coro de fondo** |
| ![Dos voces a la vez](docs/es/duet.png) | ![Coro debajo de la línea principal](docs/es/chorus.png) |
| **Forma de píldora** | **Modo mini** |
| ![Píldora con la línea entera a la vista](docs/es/pill.png) | ![Una sola línea](docs/es/mini.png) |
| **Controles** | **Ajustes rápidos** |
| ![Isla abierta con los controles](docs/es/controls.png) | ![Ajustes rápidos](docs/es/settings.png) |

<sub>Imágenes hechas con el propio motor de dibujo de la isla. En tu equipo, la fuente puede variar.</sub>

<a name="harbor-es"></a>

### ⚓ ¿Quieres mejores letras?

<div align="center">

<a href="https://github.com/synakuno/lyric-harbor"><img src="https://raw.githubusercontent.com/synakuno/lyric-harbor/main/docs/combine-es.png" width="640" alt="Lyric Harbor junta la letra de una fuente, el romaji de otra y la traducción de una tercera" /></a>

</div>

**[Lyric Harbor](https://github.com/synakuno/lyric-harbor)** es mi otro plugin para BetterLyrics. Busca la letra en varias fuentes a la vez y junta lo mejor de cada una: la letra y los tiempos de una, con el romaji y la traducción de otras. Él la busca y la isla la enseña, pero cada uno funciona sin el otro.

[⬇️ Descargar Lyric Harbor](https://github.com/synakuno/lyric-harbor/releases/latest) · [Ver todo lo que incluye](https://github.com/synakuno/lyric-harbor#espanol)

<a name="android-es"></a>

### 📱 ¿Quieres usarlo en Android?

<div align="center">

<a href="https://github.com/synakuno/AirLyrics-Plus"><img src="https://raw.githubusercontent.com/synakuno/AirLyrics-Plus/main/docs/plus/demo-card-es.gif" width="480" alt="La tarjeta de AirLyrics+ en Android, con un dúo, los controles de reproducción y un gesto que la recoge" /></a>

</div>

**[AirLyrics+](https://github.com/synakuno/AirLyrics-Plus)** lleva la isla al móvil. Es una edición no oficial de [AirLyrics](https://github.com/AirLyrics/AirLyrics), la app de letras flotantes de AndSi-327, con una tarjeta basada en Lyric Island:

- **El mismo karaoke** encima de cualquier app: elevación, brillo, dúos, segundas voces, romaji por sílabas y traducción.
- **Controles táctiles:** toca para pausar, cambiar de canción o saltar a otro punto, y desliza hacia arriba para recoger la tarjeta.
- **Letra en la pantalla de bloqueo**, también en la Now Bar de Samsung.
- **Modo clásico**, con la ventana flotante del AirLyrics original y sus fuentes, colores y animaciones.

Busca la letra por su cuenta, así que no necesita BetterLyrics ni un ordenador. Es gratis, de código abierto y funciona en Android 8.0 o posterior con procesador ARM de 64 bits.

[⬇️ Descargar AirLyrics+](https://github.com/synakuno/AirLyrics-Plus/releases/latest) · [Ver todo lo que incluye](https://github.com/synakuno/AirLyrics-Plus#espanol)

<a name="instalacion"></a>

### 📥 Instalación

1. Necesitas **Windows 10 u 11** y **BetterLyrics 1.3.565 o posterior**.
2. Descarga el archivo `.blp` de la [última versión](https://github.com/synakuno/lyric-island/releases/latest).
3. En BetterLyrics, abre **Configuración > Complementos**, instala el archivo y confirma. La aplicación se reinicia sola.

**Para actualizar,** instala el archivo nuevo encima del anterior. Tus ajustes se conservan. Desde la 0.10.0, la isla avisa una vez cuando hay una versión nueva y deja un botón en los ajustes rápidos que abre su página de descarga.

<a name="uso"></a>

### 🖱️ Uso

| Quiero… | Cómo |
| :--- | :--- |
| Abrir los controles | Pasa el ratón por encima. También se puede abrir con un clic. |
| Abrir los ajustes rápidos | Clic derecho o los tres puntos |
| Recoger la isla | La flecha **⌃**, o arrástrala hacia arriba |
| Volver a sacarla | Haz clic en la pestaña |
| Cambiar el volumen | La rueda del ratón, con la isla abierta |
| Buscar otra letra para la canción | Ajustes rápidos > **Canción y letras**, que abre esa ventana de BetterLyrics |
| Corregir una letra adelantada o atrasada | Ajustes rápidos > **Desfase** |
| Elegir con qué aplicaciones se ve | Ajustes del plugin > **Con qué aplicaciones se ve** |

El resto de opciones están en los ajustes del plugin, dentro de BetterLyrics.

<a name="desfase"></a>

### ⏱️ ¿La letra va adelantada o atrasada?

La isla usa el mismo reloj y el mismo desfase que BetterLyrics, así que los dos deberían ir a la par.

- **Una sola canción:** en los ajustes rápidos, elige **Esta canción** y usa **−** y **+**. Se guarda en BetterLyrics, así que también se corrige en sus ventanas.
- **Todas las canciones:** elige **Todas**. Este ajuste solo mueve la isla.
- **Apple Music:** le dice a Windows por dónde va con retraso. BetterLyrics compensa 1000 ms de serie, pero suelen hacer falta unos 1500. Si no has cambiado ese número, la isla usa 1500 ms por su cuenta y te avisa una vez. **Aplicar a BetterLyrics** lo pone también en sus ventanas.

Si has puesto otro desfase, siempre se respeta. La corrección se puede desactivar con **Corregir el retraso de Apple Music**, en los ajustes del plugin.

<a name="ttml-es"></a>

### 📝 Letras `.ttml`

Funciona con cualquier letra que cargue BetterLyrics, pero luce más con archivos `.ttml` sincronizados por sílabas. Para que una segunda voz salga debajo de la principal, sirve cualquiera de estas opciones:

- Un coro marcado con `ttm:role="x-bg"`.
- Una línea entera entre paréntesis que suene a la vez que otra.
- Dos líneas de cantantes distintos (`ttm:agent`) que se solapen durante buena parte del verso.

Si buscas letras con traducción al castellano, tengo un archivo en [`ttml-archive-es`](https://github.com/synakuno/ttml-archive-es). [Lyric Harbor](#harbor-es) lo carga solo.

<a name="limitaciones"></a>

### ⚠️ Limitaciones conocidas

- La isla lee datos internos de BetterLyrics que no forman parte de su kit oficial para plugins. **Una actualización de BetterLyrics puede hacer que deje de funcionar** hasta que se adapte.
- El salto en Apple Music usa la accesibilidad de Windows sobre su ventana, por lo que una actualización de Apple Music también puede afectarle.
- Al empezar una canción, Apple Music puede tardar un par de segundos en dar su posición real. Hasta entonces la letra puede dar un salto, también en BetterLyrics.
- El romaji se coloca sobre sus caracteres por cálculo. Con lecturas poco habituales, alguna parte puede caer al lado de su sitio.

<a name="privacidad"></a>

### 🔒 Privacidad

El plugin no recopila datos. Solo se conecta a GitHub, una vez al día y al abrir BetterLyrics, para ver si hay una versión nueva. No envía nada sobre ti ni sobre tu música, y se puede desactivar con **Avisar de nuevas versiones**, en los ajustes del plugin.

Para mostrar u ocultar la isla según la aplicación, solo mira el nombre del programa que estás usando, en tu propio equipo.

<a name="errores"></a>

### 🐛 Errores y sugerencias

Abre un [Issue](https://github.com/synakuno/lyric-island/issues) con tu versión de BetterLyrics, el reproductor que usas y, si es un problema con una letra, la canción y el minuto. Es un proyecto personal: lo mantengo cuando puedo. También se agradecen correcciones de las traducciones.

---

<a name="building"></a>

## 🛠️ Build / Compilar

With the .NET 10 SDK / Con el SDK de .NET 10:

```sh
dotnet build BetterLyrics.Plugins.PostProcessor.LyricIsland -c Release
```

The `.blp` is a ZIP with `BetterLyrics.Plugins.PostProcessor.LyricIsland.dll` at its root. / El `.blp` es un ZIP con ese `.dll` en la raíz.

<a name="credits"></a>

## 🙏 Credits / Créditos

- **[BetterLyrics](https://github.com/jayfunc/BetterLyrics)** — jayfunc (GPL-3.0). The app and SDK this plugin runs on. / Aplicación y SDK sobre los que funciona este plugin.
- **[DynamicRust](https://github.com/AndrewQng/DynamicRust)** — AndrewQng (GPL-3.0). Reference for moving Apple Music's progress bar. / Referencia para mover la barra de Apple Music.
- **[AMSMTCFix](https://github.com/steedsha/AMSMTCFix)** — steedsha (MIT). Reference on Apple Music's media controls on Windows. / Referencia sobre los controles multimedia de Apple Music en Windows.
- **[oyenza-studio](https://github.com/lucacadalora/oyenza-studio)** — lucacadalora. Reference for seeking in Apple Music. / Referencia para el salto en Apple Music.
- The island concept is inspired by Apple's Dynamic Island. / La idea de la isla se inspira en la Dynamic Island de Apple.

## ⚖️ License / Licencia

[GPL-3.0](LICENSE) © 2026 synakuno
