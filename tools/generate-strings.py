"""Generates the neutral (English) and Russian resource files.

Edit the table below, then run:
    python tools/generate-strings.py
"""

from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[1]
RESOURCES = ROOT / "src" / "KeyMacro.App" / "Resources"

# key: (english, russian)
STRINGS = {
    "App_Title": ("KeyMacro", "KeyMacro"),
    "Common_Ok": ("OK", "ОК"),
    "Common_Cancel": ("Cancel", "Отмена"),
    "Common_Yes": ("Yes", "Да"),
    "Common_No": ("No", "Нет"),
    "Common_Save": ("Save", "Сохранить"),
    "Common_Close": ("Close", "Закрыть"),
    "Common_Delete": ("Delete", "Удалить"),
    "Common_Error": ("Error", "Ошибка"),
    "Common_Warning": ("Warning", "Предупреждение"),
    "Common_Information": ("Information", "Информация"),
    "Common_Add": ("Add", "Добавить"),
    "Common_Remove": ("Remove", "Удалить"),
    "Common_Up": ("Up", "Вверх"),
    "Common_Down": ("Down", "Вниз"),
    "Common_NotSet": ("Not set", "Не задан"),
    "Common_JsonFilter": (
        "JSON files (*.json)|*.json|All files (*.*)|*.*",
        "JSON-файлы (*.json)|*.json|Все файлы (*.*)|*.*",
    ),

    "Main_Title": ("KeyMacro", "KeyMacro"),
    "Main_Record": ("Record", "Записать"),
    "Main_Stop": ("Stop", "Стоп"),
    "Main_Play": ("Play", "Играть"),
    "Main_New": ("New macro", "Новый макрос"),
    "Main_Duplicate": ("Duplicate", "Дублировать"),
    "Main_Delete": ("Delete", "Удалить"),
    "Main_Save": ("Save", "Сохранить"),
    "Main_SearchHint": ("Search by name", "Поиск по названию"),
    "Main_NoMacros": ("No macros yet", "Макросов пока нет"),
    "Main_NoMacrosHint": (
        "Click Record to create your first macro.",
        "Нажмите «Записать», чтобы создать первый макрос.",
    ),
    "Main_NoSelection": ("Select a macro on the left", "Выберите макрос слева"),
    "Main_Name": ("Name", "Название"),
    "Main_Hotkey": ("Hotkey", "Хоткей"),
    "Main_HotkeyHint": ("Press a combination", "Нажмите комбинацию"),
    "Main_Enabled": ("Enabled", "Включён"),
    "Main_Speed": ("Speed", "Скорость"),
    "Main_Repeat": ("Repeat", "Повтор"),
    "Main_RepeatOnce": ("Once", "Один раз"),
    "Main_RepeatCount": ("N times", "N раз"),
    "Main_RepeatInfinite": ("Infinite", "Бесконечно"),
    "Main_RepeatInfiniteShort": ("∞", "∞"),
    "Main_RepeatCountLabel": ("Count", "Количество"),
    "Main_StartDelay": ("Start delay, ms", "Задержка старта, мс"),
    "Main_Steps": ("Steps", "Шаги"),
    "Main_StepsHeaderType": ("Type", "Тип"),
    "Main_StepsHeaderAction": ("Action", "Действие"),
    "Main_StepsHeaderDelay": ("Delay, ms", "Пауза, мс"),
    "Main_AddDelay": ("Delay", "Пауза"),
    "Main_AddText": ("Text", "Текст"),
    "Main_AddKey": ("Key", "Клавиша"),
    "Main_AddClick": ("Click", "Клик"),
    "Main_RemoveStep": ("Remove step", "Удалить шаг"),
    "Main_MoveUp": ("Move up", "Выше"),
    "Main_MoveDown": ("Move down", "Ниже"),
    "Main_StatusReady": ("Ready", "Готово"),
    "Main_StatusRecording": ("Recording…", "Запись…"),
    "Main_StatusPlaying": ("Playing…", "Воспроизведение…"),
    "Main_StatusPlaybackDone": ("Playback finished", "Воспроизведение завершено"),
    "Main_StatusPlaybackStopped": ("Playback stopped", "Воспроизведение остановлено"),
    "Main_StatusSaved": ("Saved", "Сохранено"),
    "Main_RecordName": ("Recording {0}", "Запись {0}"),
    "Main_RecordEmpty": (
        "Nothing was recorded. The macro was not created.",
        "Ничего не записано. Макрос не создан.",
    ),
    "Main_RecordSaved": ("Created macro \"{0}\".", "Создан макрос «{0}»."),
    "Main_ConfirmDeleteTitle": ("Delete macro?", "Удалить макрос?"),
    "Main_ConfirmDeleteText": (
        "Delete \"{0}\"? This cannot be undone.",
        "Удалить «{0}»? Действие нельзя отменить.",
    ),
    "Main_SelectFirst": ("Select a macro first.", "Сначала выберите макрос."),
    "Main_NothingToPlay": ("The macro has no actions.", "В макросе нет действий."),
    "Main_HotkeyConflict": (
        "The hotkey {0} is already used by another program.",
        "Комбинация {0} уже занята другой программой.",
    ),
    "Main_HotkeyInvalid": ("Could not assign the hotkey.", "Не удалось назначить хоткей."),
    "Main_RecordingError": ("Could not start recording: {0}", "Не удалось начать запись: {0}"),
    "Main_PlaybackError": ("Playback error: {0}", "Ошибка воспроизведения: {0}"),
    "Main_PlaybackAccessDenied": (
        "Windows blocked the input. The active window is probably running as administrator.",
        "Windows заблокировала ввод. Скорее всего, активное окно запущено от администратора.",
    ),
    "Main_PlaybackValidation": (
        "The macro cannot be played.",
        "Макрос не может быть воспроизведён.",
    ),
    "Main_StepsCount_One": ("{0} step", "{0} шаг"),
    "Main_StepsCount_Few": ("{0} steps", "{0} шага"),
    "Main_StepsCount_Many": ("{0} steps", "{0} шагов"),
    "Main_RecordingEvents_One": ("{0} action", "{0} действие"),
    "Main_RecordingEvents_Few": ("{0} actions", "{0} действия"),
    "Main_RecordingEvents_Many": ("{0} actions", "{0} действий"),
    "Main_PlaybackPass": ("Pass {0} of {1}", "Повтор {0} из {1}"),
    "Main_PlaybackInfinite": ("Pass {0}", "Повтор {0}"),
    "Main_NewMacroName": ("New macro", "Новый макрос"),
    "Main_UntitledMacro": ("Untitled", "Без названия"),

    "Step_KeyDown": ("{0} down", "{0} вниз"),
    "Step_KeyUp": ("{0} up", "{0} вверх"),
    "Step_Text": ("Text: {0}", "Текст: {0}"),
    "Step_Delay": ("Delay", "Пауза"),
    "Step_MouseMove": ("Mouse ({0}, {1})", "Мышь ({0}, {1})"),
    "Step_MouseDown": ("{0} down ({1}, {2})", "{0} вниз ({1}, {2})"),
    "Step_MouseUp": ("{0} up ({1}, {2})", "{0} вверх ({1}, {2})"),
    "Step_Wheel": ("Wheel {0}", "Колесо {0}"),
    "Step_HWheel": ("H-wheel {0}", "Гор. колесо {0}"),
    "Step_TypeKey": ("Key", "Клавиша"),
    "Step_TypeText": ("Text", "Текст"),
    "Step_TypeDelay": ("Delay", "Пауза"),
    "Step_TypeMouse": ("Mouse", "Мышь"),
    "Step_MouseLeft": ("Left", "ЛКМ"),
    "Step_MouseRight": ("Right", "ПКМ"),
    "Step_MouseMiddle": ("Middle", "СКМ"),
    "Step_MouseX1": ("X1", "X1"),
    "Step_MouseX2": ("X2", "X2"),

    "Hotkey_None": ("Not set", "Не задан"),
    "Hotkey_Press": ("Press a combination", "Нажмите комбинацию"),
    "Key_Ctrl": ("Ctrl", "Ctrl"),
    "Key_Control": ("Ctrl", "Ctrl"),
    "Key_Alt": ("Alt", "Alt"),
    "Key_Shift": ("Shift", "Shift"),
    "Key_Win": ("Win", "Win"),
    "Key_Backspace": ("Backspace", "Backspace"),
    "Key_Tab": ("Tab", "Tab"),
    "Key_Enter": ("Enter", "Enter"),
    "Key_Escape": ("Esc", "Esc"),
    "Key_Space": ("Space", "Пробел"),
    "Key_PageUp": ("Page Up", "Page Up"),
    "Key_PageDown": ("Page Down", "Page Down"),
    "Key_End": ("End", "End"),
    "Key_Home": ("Home", "Home"),
    "Key_Left": ("Left", "Влево"),
    "Key_Up": ("Up", "Вверх"),
    "Key_Right": ("Right", "Вправо"),
    "Key_Down": ("Down", "Вниз"),
    "Key_Insert": ("Insert", "Insert"),
    "Key_Delete": ("Delete", "Delete"),
    "Key_Pause": ("Pause", "Pause"),
    "Key_CapsLock": ("Caps Lock", "Caps Lock"),
    "Key_PrintScreen": ("Print Screen", "Print Screen"),
    "Key_ScrollLock": ("Scroll Lock", "Scroll Lock"),
    "Key_NumLock": ("Num Lock", "Num Lock"),
    "Key_Num0": ("Num 0", "Num 0"),
    "Key_Num1": ("Num 1", "Num 1"),
    "Key_Num2": ("Num 2", "Num 2"),
    "Key_Num3": ("Num 3", "Num 3"),
    "Key_Num4": ("Num 4", "Num 4"),
    "Key_Num5": ("Num 5", "Num 5"),
    "Key_Num6": ("Num 6", "Num 6"),
    "Key_Num7": ("Num 7", "Num 7"),
    "Key_Num8": ("Num 8", "Num 8"),
    "Key_Num9": ("Num 9", "Num 9"),
    "Key_Multiply": ("Num *", "Num *"),
    "Key_Add": ("Num +", "Num +"),
    "Key_Subtract": ("Num -", "Num -"),
    "Key_Decimal": ("Num .", "Num ."),
    "Key_Divide": ("Num /", "Num /"),
    "Key_Plus": ("Plus", "Плюс"),
    "Key_LShift": ("Left Shift", "Левый Shift"),
    "Key_RShift": ("Right Shift", "Правый Shift"),
    "Key_LControl": ("Left Ctrl", "Левый Ctrl"),
    "Key_RControl": ("Right Ctrl", "Правый Ctrl"),
    "Key_LAlt": ("Left Alt", "Левый Alt"),
    "Key_RAlt": ("Right Alt", "Правый Alt"),
    "Key_LWin": ("Win", "Win"),
    "Key_RWin": ("Win", "Win"),
    "Key_Apps": ("Menu", "Меню"),
    "Key_Sleep": ("Sleep", "Сон"),

    "Settings_Title": ("Settings", "Настройки"),
    "Settings_General": ("General", "Общие"),
    "Settings_Recording": ("Recording", "Запись"),
    "Settings_Playback": ("Playback", "Воспроизведение"),
    "Settings_Language": ("Language", "Язык"),
    "Settings_LanguageHint": (
        "Applied after restarting the app.",
        "Применяется после перезапуска приложения.",
    ),
    "Settings_LanguageSystem": ("System", "Системный"),
    "Settings_LanguageRussian": ("Russian", "Русский"),
    "Settings_LanguageEnglish": ("English", "English"),
    "Settings_Theme": ("Theme", "Тема"),
    "Settings_ThemeSystem": ("System", "Системная"),
    "Settings_ThemeLight": ("Light", "Светлая"),
    "Settings_ThemeDark": ("Dark", "Тёмная"),
    "Settings_StartWithWindows": ("Start with Windows", "Запускать при входе в Windows"),
    "Settings_AutostartHint": (
        "Adds a per-user logon task for this account.",
        "Создаёт задачу входа в систему для этой учётной записи.",
    ),
    "Settings_MinimizeToTray": ("Minimize to tray", "Сворачивать в трей"),
    "Settings_MinimizeHint": (
        "Closing the window keeps KeyMacro in the tray.",
        "Закрытие окна оставляет KeyMacro в трее.",
    ),
    "Settings_RecordMouseMovement": (
        "Record mouse movement",
        "Записывать движение мыши",
    ),
    "Settings_MouseThreshold": (
        "Mouse movement threshold, px",
        "Порог движения мыши, px",
    ),
    "Settings_Countdown": ("Countdown, s", "Обратный отсчёт, с"),
    "Settings_MaxDelay": (
        "Maximum recorded delay, ms",
        "Максимальная пауза при записи, мс",
    ),
    "Settings_DefaultStartDelay": (
        "Default start delay, ms",
        "Задержка старта по умолчанию, мс",
    ),
    "Settings_DefaultSpeed": ("Default speed", "Скорость по умолчанию"),
    "Settings_RecordHotkey": ("Record hotkey", "Хоткей записи"),
    "Settings_PanicHotkey": ("Panic stop", "Аварийная остановка"),
    "Settings_PanicHint": (
        "Stops recording and playback from any app.",
        "Останавливает запись и воспроизведение из любой программы.",
    ),
    "Settings_Save": ("Save", "Сохранить"),
    "Settings_Cancel": ("Cancel", "Отмена"),
    "Settings_About": ("About", "О программе"),
    "Settings_Saved": ("Settings saved.", "Настройки сохранены."),
    "Settings_SaveError": ("Could not save settings: {0}", "Не удалось сохранить настройки: {0}"),
    "Settings_AutostartError": (
        "Could not change autostart: {0}",
        "Не удалось изменить автозапуск: {0}",
    ),
    "Settings_RestartTitle": ("Restart required", "Нужен перезапуск"),
    "Settings_RestartText": (
        "The language will change after a restart. Restart now?",
        "Язык изменится после перезапуска. Перезапустить сейчас?",
    ),
    "Settings_RestartNow": ("Restart now", "Перезапустить"),
    "Settings_RestartLater": ("Later", "Позже"),
    "Settings_HotkeyConflict": (
        "The hotkey {0} is already used.",
        "Комбинация {0} уже занята.",
    ),
    "Settings_HotkeyEmptyRecord": (
        "The record hotkey is not set. Recording can only be started from the window.",
        "Хоткей записи не задан. Запись можно начать только из окна.",
    ),
    "Settings_HotkeyEmptyPanic": (
        "The panic key is not set. Playback can only be stopped from the window.",
        "Аварийная клавиша не задана. Остановить воспроизведение можно только из окна.",
    ),
    "Settings_InvalidNumber": (
        "Enter a number from {0} to {1}.",
        "Введите число от {0} до {1}.",
    ),

    "Tray_Open": ("Open", "Открыть"),
    "Tray_Record": ("Record", "Записать"),
    "Tray_Stop": ("Stop", "Остановить"),
    "Tray_Settings": ("Settings", "Настройки"),
    "Tray_About": ("About", "О программе"),
    "Tray_Exit": ("Exit", "Выход"),
    "Tray_BalloonTitle": ("KeyMacro", "KeyMacro"),
    "Tray_RecordingStarted": (
        "Recording started. Press the hotkey again to stop.",
        "Запись началась. Нажмите хоткей ещё раз, чтобы остановить.",
    ),
    "Tray_DataRecovered": (
        "The data file was damaged. A backup was loaded.",
        "Файл данных был повреждён. Загружена резервная копия.",
    ),
    "Tray_DataReset": (
        "The data file was damaged. Default data was created.",
        "Файл данных был повреждён. Созданы данные по умолчанию.",
    ),
    "Tray_HotkeyConflicts": (
        "Could not register hotkeys: {0}",
        "Не удалось зарегистрировать хоткеи: {0}",
    ),

    "About_Title": ("About KeyMacro", "О программе KeyMacro"),
    "About_Version": ("Version", "Версия"),
    "About_Build": ("Build", "Сборка"),
    "About_Description": (
        "Local macro recorder for Windows.",
        "Локальный рекордер макросов для Windows.",
    ),
    "About_Privacy": (
        "The app uses no network, telemetry or accounts. All data is stored locally.",
        "Приложение не использует сеть, телеметрию и аккаунты. Все данные хранятся локально.",
    ),
    "About_License": ("MIT License", "Лицензия MIT"),
    "About_Close": ("Close", "Закрыть"),
    "About_Copyright": ("© 2026 KeyMacro", "© 2026 KeyMacro"),

    "Overlay_Recording": ("Recording", "Запись"),
    "Overlay_Stop": ("Stop", "Стоп"),
    "Overlay_Countdown": ("Starting in {0}", "Старт через {0}"),
    "Overlay_Ready": ("Get ready…", "Приготовьтесь…"),

    "Prompt_TextTitle": ("Text", "Текст"),
    "Prompt_TextLabel": ("Enter text:", "Введите текст:"),
    "Prompt_DelayTitle": ("Delay", "Пауза"),
    "Prompt_DelayLabel": ("Milliseconds:", "Миллисекунды:"),
    "Prompt_KeyTitle": ("Key", "Клавиша"),
    "Prompt_KeyLabel": (
        "Press a key or combination:",
        "Нажмите клавишу или комбинацию:",
    ),
    "Prompt_InvalidNumber": ("Enter a whole number.", "Введите целое число."),
    "Prompt_EmptyText": ("Text cannot be empty.", "Текст не может быть пустым."),
    "Prompt_Apply": ("Add", "Добавить"),
    "Prompt_Cancel": ("Cancel", "Отмена"),
    "Prompt_KeyClear": ("Clear", "Очистить"),

    "Validation_EmptyName": (
        "The macro needs a name.",
        "У макроса должно быть название.",
    ),
    "Validation_NameTooLong": (
        "The name is longer than {0} characters.",
        "Название длиннее {0} символов.",
    ),
    "Validation_NoSteps": ("The macro has no steps.", "В макросе нет шагов."),
    "Validation_NoActionSteps": (
        "The macro has only delays.",
        "В макросе нет действий, только паузы.",
    ),
    "Validation_TooManySteps": (
        "Too many steps (maximum {0}).",
        "Слишком много шагов (максимум {0}).",
    ),
    "Validation_SpeedOutOfRange": (
        "Speed must be between 0.25 and 4.",
        "Скорость должна быть от 0.25 до 4.",
    ),
    "Validation_RepeatCountOutOfRange": (
        "Repeat count must be from 1 to {0}.",
        "Количество повторов должно быть от 1 до {0}.",
    ),
    "Validation_StartDelayOutOfRange": (
        "Start delay must be from 0 to {0} ms.",
        "Задержка старта должна быть от 0 до {0} мс.",
    ),
    "Validation_InvalidKey": (
        "Invalid key in the steps.",
        "Некорректная клавиша в шагах.",
    ),
    "Validation_InvalidDelay": (
        "Delay must be from 0 to {0} ms.",
        "Пауза должна быть от 0 до {0} мс.",
    ),
    "Validation_TextTooLong": (
        "Text is longer than {0} characters.",
        "Текст длиннее {0} символов.",
    ),

    "Data_SaveError": ("Could not save macros: {0}", "Не удалось сохранить макросы: {0}"),

    "App_StartFailed": (
        "KeyMacro could not start: {0}",
        "Не удалось запустить KeyMacro: {0}",
    ),
    "App_UnexpectedError": (
        "An unexpected error occurred: {0}",
        "Произошла непредвиденная ошибка: {0}",
    ),

    "Main_Subtitle": (
        "Keyboard and mouse macro recorder",
        "Запись и воспроизведение макросов клавиатуры и мыши",
    ),
    "Main_Library": ("Library", "Библиотека"),
    "Main_LibraryHint": (
        "Stored on this PC",
        "Хранятся на этом компьютере",
    ),
    "Main_Parameters": ("Parameters", "Параметры"),
    "Main_StepsHeaderIndex": ("#", "№"),
    "Main_Macros": ("Macros", "Макросы"),
    "Main_Macro": ("Macro", "Макрос"),
    "Main_Disabled": ("Disabled", "Выключен"),
    "Main_AllSaved": ("All changes saved", "Все изменения сохранены"),
    "Main_Unsaved": ("Unsaved changes", "Есть изменения"),
    "Main_SaveFailed": ("Could not save changes", "Не удалось сохранить изменения"),
    "Main_Search": ("Search", "Поиск"),
    "Main_NoSearchResults": ("Nothing found", "Ничего не найдено"),
    "Main_ClearSearch": ("Clear search", "Сбросить поиск"),
    "Main_NoSelectionHint": (
        "Create a macro or pick one in the list.",
        "Создайте макрос или выберите его в списке.",
    ),
    "Main_StatusHint": (
        "F12 stops recording and playback · Ctrl+N new macro · Ctrl+S saves",
        "F12 останавливает запись и воспроизведение · Ctrl+N новый макрос · Ctrl+S сохраняет",
    ),
    "Main_StatusHintFormat": (
        "{0} stops recording and playback · Ctrl+S saves",
        "{0} останавливает запись и воспроизведение · Ctrl+S сохраняет",
    ),
    "Main_StatusHintNoPanic": (
        "Stop recording or playback from the window · Ctrl+S saves",
        "Остановка записи и воспроизведения из окна · Ctrl+S сохраняет",
    ),
    "Main_ImportInvalid": (
        "The file is not a valid KeyMacro JSON file.",
        "Файл не является корректным JSON KeyMacro.",
    ),
    "Main_ImportSkipped": (
        "Skipped entries: {0}.",
        "Пропущено записей: {0}.",
    ),
    "Main_NoSteps": ("No steps yet", "Шагов пока нет"),
    "Main_NoStepsHint": (
        "Record a macro or add steps with the buttons above.",
        "Запишите макрос или добавьте шаги кнопками выше.",
    ),
    "Main_EditStep": ("Edit", "Изменить"),
    "Main_EditStepHint": (
        "Double-click a step to edit it.",
        "Дважды щёлкните шаг, чтобы изменить его.",
    ),
    "Main_EditClickHint": (
        "A mouse click can be moved or deleted, but not edited. Record again or add a new click.",
        "Клик мыши можно переместить или удалить, но не изменить. Запишите заново или добавьте новый клик.",
    ),
    "Main_MacroHotkeyConflict": (
        "\"{0}\": the hotkey {1} is already used.",
        "«{0}»: комбинация {1} уже занята.",
    ),
    "Main_HookFailed": (
        "Input hooks are unavailable: {0}. Recording will not work.",
        "Хуки ввода недоступны: {0}. Запись не будет работать.",
    ),
    "Main_HotkeyServiceFailed": (
        "Global hotkeys are unavailable: {0}.",
        "Глобальные хоткеи недоступны: {0}.",
    ),
    "Main_CopyName": ("{0} — copy", "{0} — копия"),
    "Main_ImportTitle": ("Import macros", "Импорт макросов"),
    "Main_ImportEmpty": (
        "The file contains no macros.",
        "В файле нет макросов.",
    ),
    "Main_ImportConfirm": (
        "Add {0} to the library?",
        "Добавить {0} в библиотеку?",
    ),
    "Main_ImportDone": ("Imported: {0}.", "Импортировано: {0}."),
    "Main_ImportCount_One": ("{0} macro", "{0} макрос"),
    "Main_ImportCount_Few": ("{0} macros", "{0} макроса"),
    "Main_ImportCount_Many": ("{0} macros", "{0} макросов"),
    "Main_ExportTitle": ("Export library", "Экспорт библиотеки"),
    "Main_ExportMacroTitle": ("Export macro", "Экспорт макроса"),
    "Main_ExportDone": ("Saved to {0}", "Сохранено в {0}"),
    "Main_Export": ("Export", "Экспорт"),
    "Main_Import": ("Import", "Импорт"),
    "Main_MacrosCount_One": ("{0} macro", "{0} макрос"),
    "Main_MacrosCount_Few": ("{0} macros", "{0} макроса"),
    "Main_MacrosCount_Many": ("{0} macros", "{0} макросов"),
    "Main_Summary": ("{0} · {1}", "{0} · {1}"),

    "Step_KeyPress": ("Press {0}", "Нажать {0}"),
    "Step_Click": ("{0} click ({1}, {2})", "Клик {0} ({1}, {2})"),
    "Step_TypeClick": ("Click", "Клик"),

    "Hotkey_TabInvalid": (
        "Tab cannot be used in a hotkey. Press another key.",
        "Tab нельзя использовать в хоткее. Нажмите другую клавишу.",
    ),

    "Overlay_Playing": ("Playing", "Воспроизведение"),
    "Overlay_RecordingStats": ("{0} · {1}", "{0} · {1}"),
    "Overlay_Actions_One": ("{0} action", "{0} действие"),
    "Overlay_Actions_Few": ("{0} actions", "{0} действия"),
    "Overlay_Actions_Many": ("{0} actions", "{0} действий"),

    "Settings_Subtitle": (
        "Recording, playback and interface preferences",
        "Параметры записи, воспроизведения и интерфейса",
    ),
    "Settings_GeneralHint": (
        "Startup, appearance and language.",
        "Запуск, оформление и язык.",
    ),
    "Settings_RecordingHint": (
        "What gets captured and how recording starts.",
        "Что записывается и как начинается запись.",
    ),
    "Settings_PlaybackHint": (
        "Defaults for new macros and the emergency stop.",
        "Значения по умолчанию и аварийная остановка.",
    ),
    "Settings_DataHint": (
        "Files stay under your Windows profile.",
        "Файлы хранятся в профиле Windows.",
    ),
    "Settings_ThemeHint": (
        "Applied immediately after saving.",
        "Применяется сразу после сохранения.",
    ),
    "Settings_MouseThresholdHint": (
        "Smaller pointer movements are ignored.",
        "Меньшие перемещения указателя игнорируются.",
    ),
    "Settings_CountdownHint": (
        "Seconds before recording starts.",
        "Секунды до начала записи.",
    ),
    "Settings_MaxDelayHint": (
        "Long pauses are capped at this value.",
        "Длинные паузы ограничиваются этим значением.",
    ),
    "Settings_RecordHotkeyHint": (
        "Works from any application.",
        "Работает из любой программы.",
    ),
    "Settings_DefaultStartDelayHint": (
        "Time to switch to the target window.",
        "Время, чтобы переключиться в нужное окно.",
    ),
    "Settings_DefaultSpeedHint": (
        "Initial speed for new macros.",
        "Начальная скорость новых макросов.",
    ),
    "Settings_Data": ("Data", "Данные"),
    "Settings_DataLocation": ("Data folder", "Папка данных"),
    "Settings_LogsLocation": ("Logs folder", "Папка журналов"),
    "Settings_OpenDataFolder": ("Open data folder", "Открыть папку данных"),
    "Settings_OpenLogs": ("Open logs", "Открыть журналы"),
    "Settings_ResetDefaults": ("Reset to defaults", "Сбросить настройки"),
    "Settings_ResetDefaultsHint": (
        "Restore every value on this page.",
        "Вернуть значения по умолчанию на этой странице.",
    ),
    "Settings_HotkeySame": (
        "The record hotkey and the panic key must be different.",
        "Хоткей записи и аварийная клавиша должны различаться.",
    ),

    "Tray_StopRecord": ("Stop recording", "Остановить запись"),
    "Tray_Tooltip": ("KeyMacro — {0} macros", "KeyMacro — макросов: {0}"),
    "Tray_CloseToTrayTitle": (
        "KeyMacro is still running",
        "KeyMacro продолжает работать",
    ),
    "Tray_CloseToTrayText": (
        "The app was minimized to the tray. Use the tray icon or the record hotkey.",
        "Приложение свёрнуто в трей. Используйте значок в трее или хоткей записи.",
    ),

    "About_DataLocation": ("Data folder", "Папка данных"),
    "Prompt_Range": ("From {0} to {1}", "От {0} до {1}"),

    "Window_Minimize": ("Minimize", "Свернуть"),
    "Window_Maximize": ("Maximize", "Развернуть"),
    "Window_Restore": ("Restore", "Восстановить"),
    "Window_Close": ("Close", "Закрыть"),
}


def write_resx(path: Path, language: int) -> None:
    lines = [
        '<?xml version="1.0" encoding="utf-8"?>',
        '<root>',
        '  <resheader name="resmimetype">',
        '    <value>text/microsoft-resx</value>',
        '  </resheader>',
        '  <resheader name="version">',
        '    <value>2.0</value>',
        '  </resheader>',
        '  <resheader name="reader">',
        '    <value>System.Resources.ResXResourceReader, System.Windows.Forms, '
        "Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>",
        '  </resheader>',
        '  <resheader name="writer">',
        '    <value>System.Resources.ResXResourceWriter, System.Windows.Forms, '
        "Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>",
        '  </resheader>',
    ]
    for key in sorted(STRINGS):
        value = STRINGS[key][language]
        lines.append(f'  <data name="{escape(key)}" xml:space="preserve">')
        lines.append(f"    <value>{escape(value)}</value>")
        lines.append("  </data>")
    lines.append("</root>")
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")


def main() -> None:
    write_resx(RESOURCES / "Strings.resx", 0)
    write_resx(RESOURCES / "Strings.ru.resx", 1)
    print(f"Wrote {len(STRINGS)} strings to {RESOURCES}")


if __name__ == "__main__":
    main()
