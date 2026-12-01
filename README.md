# DiskLauncher
Launcher simple que permite instalar/desinstalar y ejecutar aplicaciones y juegos instalador mediante Inno Setup.

Aplicación WinForms para Windows. El launcher se distribuye en la raíz del disco junto a `launcher.json`, el instalador y, opcionalmente, la carpeta de contenido extra configurada (en la configuración actual, `Extras`).

## Configuración

Edita `launcher.json` antes de distribuirlo. Sustituye `applicationGuid` por el GUID real del juego; si se deja vacío, el launcher lo indicará y no podrá detectar la instalación:

- `displayName`: título que aparece en la ventana.
- `applicationGuid`: GUID registrado por el instalador bajo `...\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\{GUID}`.
- `installerPath` y `installerArguments`: instalador relativo a la raíz del disco y sus argumentos. El botón "Instalar" solo aparece si el archivo configurado existe.
- `extrasDirectory`: carpeta opcional de contenido extra, relativa a la raíz del disco. El botón solo aparece si existe.
- `simulateInstalled`: si es `true`, simula que el juego está instalado sin consultar el registro. Los botones de juego se muestran aunque los ejecutables no existan y se resuelven relativos a la raíz del launcher. No se muestra el botón de desinstalar.
- `backgroundColor`: color de fondo de la ventana en hexadecimal `#RRGGBB`.
- `backgroundImage`: ruta opcional de una imagen relativa a la raíz del disco. Si existe, el área de la ventana toma sus dimensiones; si falta o se omite, el tamaño predeterminado es 600×480 y se usa `backgroundColor`.
- `titleEnabled`: si es `true`, muestra el título en la parte superior; si es `false`, oculta completamente la etiqueta del título.
- `titleBackgroundColor`: color de fondo de la etiqueta del título en hexadecimal `#RRGGBB`.
- `titleBackgroundOpacity`: opacidad del fondo de la etiqueta del título como porcentaje entero entre `0` (transparente) y `100` (opaco).
- `titleFont`: familia tipográfica del título, por ejemplo `"Segoe UI"` o `"Arial"`.
- `titleFontSize`: tamaño de la fuente del título en puntos. Debe estar entre `1` y `200`.
- `buttonsColor` y `buttonsOpacity`: color hexadecimal `#RRGGBB` y opacidad de los botones como porcentaje entero entre `0` y `100`.
- `buttonsFont`: familia tipográfica de los botones, por ejemplo `"Segoe UI"` o `"Arial"`.
- `buttonsFontSize`: tamaño de la fuente de los botones en puntos. Debe estar entre `1` y `200`.
- `buttonsBorderSize`: grosor del contorno de los botones en píxeles, entre `0` (sin contorno) y `10`.
- `buttonsBorderColor`: color hexadecimal `#RRGGBB` del contorno de los botones.
- `buttonsVPos` y `buttonsHPos`: posición vertical y horizontal del conjunto de botones como porcentajes enteros entre `0` y `100`. `0` los coloca al inicio, `50` en el centro y `100` al final del área disponible.
- `buttonsOrder`: orientación del conjunto de botones. Usa `"vertical"` para apilarlos o `"horizontal"` para colocarlos en fila.
- `games`: lista de juegos, cada uno con `name` (etiqueta del botón), `executablePath` (ruta relativa a `InstallLocation` del registro) y `gameArguments` (argumentos opcionales para ese ejecutable). Se muestra un botón por cada ejecutable que exista.

El launcher busca el GUID en las vistas de registro de 64 y 32 bits de `HKEY_LOCAL_MACHINE` y `HKEY_CURRENT_USER`. Reconoce tanto la clave `{GUID}` como `{GUID}_is1` (Inno Setup). Usa `InstallLocation` para resolver las rutas de ejecutables configuradas y `UninstallString` para desinstalar. No es necesario que el instalador registre las rutas individuales de los ejecutables.

## Compilación y distribución

Con .NET 10 SDK:

```powershell
dotnet publish .\GameDiscLauncher.csproj -c Release -r win-x64 --self-contained true -o .\publish
```

La publicación genera un `GameDiscLauncher.exe` autocontenido en `publish\`, con la configuración integrada. Si `backgroundImage` está configurado, distribuye también el archivo de imagen junto al ejecutable. Puedes copiar solo el ejecutable para iniciarlo si no usas una imagen externa; si colocas un `launcher.json` junto a él, ese archivo sobrescribe la configuración integrada. Para que las opciones de instalación y contenido extra funcionen, coloca también el instalador y la carpeta `Extras` correspondiente en la raíz del disco.
