using System.Windows;

namespace OverOverlay;

internal static class Words
{
    public static void Set(Window window, bool spanish)
    {
        var labels = window.Resources;
        labels["UiLibrary"] = spanish ? "Biblioteca" : "Library";
        labels["UiNew"] = spanish ? "+  _Nuevo" : "+  _New";
        labels["UiImport"] = spanish ? "_Importar" : "_Import";
        labels["UiSettings"] = spanish ? "Ajustes" : "Settings";
        labels["UiSaveddesigns"] = spanish ? "Diseños guardados" : "Saved designs";
        labels["UiFavorite"] = spanish ? "Favorito" : "Favorite";
        labels["UiPintotop"] = spanish ? "Fijar arriba" : "Pin to top";
        labels["UiEdit"] = spanish ? "Editar" : "Edit";
        labels["UiExportaPNGcopy"] = spanish ? "Exportar una copia en PNG" : "Export a PNG copy";
        labels["UiExport"] = spanish ? "Exportar" : "Export";
        labels["UiDetails"] = spanish ? "Detalles" : "Details";
        labels["UiReset"] = spanish ? "Restablecer" : "Reset";
        labels["UiQuickadjustments"] = spanish ? "Ajustes rápidos" : "Quick adjustments";
        labels["UiScale"] = spanish ? "Escala" : "Scale";
        labels["UiOpacity"] = spanish ? "Opacidad" : "Opacity";
        labels["UiOffsetX"] = spanish ? "Posición X" : "Offset X";
        labels["UiOffsetY"] = spanish ? "Posición Y" : "Offset Y";
        labels["UiColormask"] = spanish ? "Máscara de color" : "Color mask";
        labels["UiFirstcolor"] = spanish ? "Primer color" : "First color";
        labels["UiSecondcolor"] = spanish ? "Segundo color" : "Second color";
        labels["UiBack"] = spanish ? "‹  Volver" : "‹  Back";
        labels["UiDesignname"] = spanish ? "Nombre del diseño" : "Design name";
        labels["UiChangethenametosaveacopy"] = spanish ? "Cambia el nombre para guardar una copia" : "Change the name to save a copy";
        labels["UiSaveandshow"] = spanish ? "Guardar y _mostrar" : "Save and sho_w";
        labels["UiSave"] = spanish ? "_Guardar" : "_Save";
        labels["UiActualsize"] = spanish ? "Tamaño real" : "Actual size";
        labels["UiLightbackground"] = spanish ? "Fondo claro" : "Light background";
        labels["UiRightdragtoeraseUsethearr"] = spanish ? "Arrastra con el botón derecho para borrar. Dibuja con las flechas y la barra espaciadora." : "Right-drag to erase. Use the arrow keys and Space to draw.";
        labels["UiUndo"] = spanish ? "_Deshacer" : "_Undo";
        labels["UiUndostrokeCtrlZ"] = spanish ? "Deshacer trazo (Ctrl+Z)" : "Undo stroke (Ctrl+Z)";
        labels["UiErase"] = spanish ? "Borrar" : "Erase";
        labels["UiPencil"] = spanish ? "Lápiz" : "Pencil";
        labels["UiEdithuesaturationbrightne"] = spanish ? "Editar tono, saturación, brillo, hexadecimal o RGB" : "Edit hue, saturation, brightness, hex or RGB";
        labels["UiInkopacity"] = spanish ? "Opacidad del lápiz" : "Ink opacity";
        labels["UiDrawinggrid"] = spanish ? "Cuadrícula de dibujo" : "Drawing grid";
        labels["UiDragtodrawRightdragtoeras"] = spanish ? "Arrastra para dibujar o usa las flechas y la barra espaciadora" : "Drag to draw · Right drag to erase · Arrows and Space to paint";
        labels["UiDone"] = spanish ? "Listo" : "Done";
        labels["UiAppearance"] = spanish ? "Apariencia" : "Appearance";
        labels["UiInterfacelanguage"] = spanish ? "Idioma de la interfaz" : "Interface language";
        labels["UiTheme"] = spanish ? "Tema" : "Theme";
        labels["UiUseWindowsaccent"] = spanish ? "Usar el color de énfasis de Windows" : "Use Windows accent";
        labels["UiFollowthesystemaccentcolo"] = spanish ? "Usa el color elegido en el sistema." : "Follow the system accent color.";
        labels["UiWindowbehavior"] = spanish ? "Ventana" : "Window behavior";
        labels["UiMinimizetotray"] = spanish ? "Minimizar a la bandeja" : "Minimize to tray";
        labels["UiKeeptheeditoroffthetaskba"] = spanish ? "Oculta el editor de la barra de tareas al minimizarlo." : "Keep the editor off the taskbar when minimized.";
        labels["UiClosetotray"] = spanish ? "Cerrar a la bandeja" : "Close to tray";
        labels["UiUseExitinthetraymenutoqui"] = spanish ? "Usa Salir en la bandeja para cerrar la aplicación." : "Use Exit in the tray menu to quit.";
        labels["UiVisibility"] = spanish ? "Visibilidad" : "Visibility";
        labels["UiGlobalshortcut"] = spanish ? "Atajo global" : "Global shortcut";
        labels["UiBackspaceclearsthebinding"] = spanish ? "Retroceso elimina el atajo. Esc cancela." : "Backspace clears the binding. Esc cancels.";
        labels["UiShortcutbehavior"] = spanish ? "Modo de activación" : "Shortcut behavior";
        labels["UiHoldshowsthecrosshairunti"] = spanish ? "Al mantener pulsada la tecla, la mira aparece hasta soltarla." : "Hold shows the crosshair until you release the key.";
        labels["UiDesigndetails"] = spanish ? "Detalles del diseño" : "Design details";
        labels["UiSwitchtothisdesign"] = spanish ? "Cambiar a este diseño" : "Switch to this design";
        labels["UiSelectitfromanyappwithout"] = spanish ? "Selecciónalo desde otra aplicación sin abrir el editor." : "Select it from any app without opening the editor.";
        labels["UiInformation"] = spanish ? "Información" : "Information";
        labels["UiExportsavesalocalPNGwiths"] = spanish ? "Al exportar se aplican escala, color y opacidad. El PNG no incluye la posición en pantalla." : "Export saves a local PNG with scale, color and opacity applied. Screen offsets stay local.";
        labels["UiEditcolor"] = spanish ? "Editar color" : "Edit color";
        labels["UiCustomink"] = spanish ? "Color personalizado" : "Custom ink";
        labels["UiHue"] = spanish ? "Tono" : "Hue";
        labels["UiRed"] = spanish ? "Rojo" : "Red";
        labels["UiGreen"] = spanish ? "Verde" : "Green";
        labels["UiBlue"] = spanish ? "Azul" : "Blue";
        labels["UiCancel"] = spanish ? "Cancelar" : "Cancel";
        labels["UiUsecolor"] = spanish ? "Usar color" : "Use color";
    }
}
