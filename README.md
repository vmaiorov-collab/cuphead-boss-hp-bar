# Cuphead Boss HP Bar

Плагин [BepInEx 5](https://github.com/BepInEx/BepInEx) для Cuphead: аккуратная полоса здоровья босса вверху экрана.

- полоса разбита на сегменты по фазам босса, сначала пустеет правый (первая фаза);
- красная заливка с бликом, пульсирующий золотой край на текущей фазе;
- светлый «след» урона, который плавно догоняет заливку;
- цифры `1892 / 2600` и подпись `ФАЗА 2 / 3`;
- появляется только в битвах с боссами и плавно исчезает после.

Никаких читов: плагин только читает здоровье и фазы из игры. Работает на версии игры 1.3+ (с DLC и без).

## Установка на Windows (Steam)

1. Скачай `BossHPBar-Windows.zip` со страницы [Releases](../../releases) и распакуй целиком.
2. Закрой Cuphead.
3. Дважды кликни `install.bat`. Скрипт сам найдёт игру в Steam, скачает BepInEx 5 и положит плагин.
4. Запускай Cuphead через Steam как обычно.

Удаление: `uninstall.bat`.

Вручную: распакуй [BepInEx_win_x64](https://github.com/BepInEx/BepInEx/releases) в папку игры (рядом с `Cuphead.exe`)
и положи `BossHPBar.dll` в `BepInEx\plugins`.

## Установка на macOS

1. Распакуй [BepInEx_macos_universal](https://github.com/BepInEx/BepInEx/releases) рядом с `Cuphead.app`.
2. Положи `BossHPBar.dll` в `BepInEx/plugins`.
3. В `run_bepinex.sh` укажи `executable_name="Cuphead.app"` и запускай игру из Терминала: `./run_bepinex.sh`.
   Обычный запуск иконкой загружает игру без модов.

## Проверка

В `BepInEx/LogOutput.log` должна быть строка `Boss HP Bar loaded`.

## Сборка

Нужен .NET SDK (для компилятора C#), библиотеки игры и BepInEx:

```sh
MANAGED=/путь/к/Cuphead_Data/Managed BEPINEX=/путь/к/BepInEx/core ./build.sh
```

Результат: `build/BossHPBar.dll`.

## Лицензия

MIT
