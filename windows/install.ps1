# Установка полосы здоровья босса (BossHPBar) для Cuphead из Steam.
# Запуск: двойной клик по install.bat (или uninstall.bat для удаления).
param(
    [switch]$Uninstall,
    [string]$GamePath
)

$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$here = Split-Path -Parent $MyInvocation.MyCommand.Path

function Say($text, $color = 'Gray') { Write-Host $text -ForegroundColor $color }

function Find-Cuphead {
    $libs = @()
    $steam = $null
    foreach ($key in 'HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam', 'HKLM:\SOFTWARE\Valve\Steam') {
        try {
            $p = Get-ItemProperty -Path $key -ErrorAction Stop
            if ($p.SteamPath) { $steam = $p.SteamPath; break }
            if ($p.InstallPath) { $steam = $p.InstallPath; break }
        } catch {}
    }
    if ($steam) {
        $steam = $steam -replace '/', '\'
        $libs += $steam
        $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
        if (Test-Path $vdf) {
            foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"')) {
                $libs += ($m.Groups[1].Value -replace '\\\\', '\')
            }
        }
    }
    foreach ($lib in ($libs | Select-Object -Unique)) {
        $dir = Join-Path $lib 'steamapps\common\Cuphead'
        if (Test-Path (Join-Path $dir 'Cuphead.exe')) { return $dir }
    }
    return $null
}

function Get-ExeArch($exe) {
    $bytes = [IO.File]::ReadAllBytes($exe)
    $pe = [BitConverter]::ToInt32($bytes, 0x3C)
    $machine = [BitConverter]::ToUInt16($bytes, $pe + 4)
    if ($machine -eq 0x8664) { return 'x64' }
    return 'x86'
}

try {
    if (-not $GamePath) { $GamePath = Find-Cuphead }
    if (-not $GamePath) {
        Say 'Не нашёл Cuphead в библиотеках Steam.' Yellow
        Say 'Steam -> правый клик по Cuphead -> Управление -> Просмотреть локальные файлы,'
        Say 'скопируй путь из адресной строки проводника и вставь сюда.'
        $GamePath = (Read-Host 'Папка игры').Trim('"', ' ')
    }
    $exe = Join-Path $GamePath 'Cuphead.exe'
    if (-not (Test-Path $exe)) { throw "В папке '$GamePath' нет Cuphead.exe." }
    Say "Папка игры: $GamePath" Cyan

    if (Get-Process -Name 'Cuphead' -ErrorAction SilentlyContinue) {
        throw 'Cuphead сейчас запущен. Закрой игру и запусти скрипт ещё раз.'
    }

    if ($Uninstall) {
        foreach ($f in 'winhttp.dll', 'doorstop_config.ini', '.doorstop_version', 'changelog.txt') {
            $p = Join-Path $GamePath $f
            if (Test-Path $p) { Remove-Item $p -Force; Say "Удалено: $f" }
        }
        $bep = Join-Path $GamePath 'BepInEx'
        if (Test-Path $bep) { Remove-Item $bep -Recurse -Force; Say 'Удалено: BepInEx\' }
        Say 'Мод удалён. Игра снова без модов.' Green
        return
    }

    $plugin = Join-Path $here 'BepInEx\plugins\BossHPBar.dll'
    if (-not (Test-Path $plugin)) { throw "Не найден $plugin. Распакуй архив целиком и запусти скрипт из него." }

    $bepCore = Join-Path $GamePath 'BepInEx\core\BepInEx.dll'
    $loader = Join-Path $GamePath 'winhttp.dll'
    if ((Test-Path $bepCore) -and (Test-Path $loader)) {
        Say 'BepInEx уже установлен, пропускаю скачивание.'
    } else {
        $arch = Get-ExeArch $exe
        Say "Игра $arch-битная, ищу BepInEx 5 для Windows $arch..."
        $headers = @{ 'User-Agent' = 'BossHPBar-installer' }
        $releases = Invoke-RestMethod -Uri 'https://api.github.com/repos/BepInEx/BepInEx/releases?per_page=50' -Headers $headers
        $asset = $null
        foreach ($r in $releases) {
            if ($r.prerelease -or $r.tag_name -notlike 'v5.*') { continue }
            $asset = $r.assets | Where-Object { $_.name -match "^BepInEx_(win_)?$($arch)_5\.[\d\.]+\.zip$" } | Select-Object -First 1
            if ($asset) { break }
        }
        if (-not $asset) { throw 'Не удалось найти BepInEx 5 на GitHub. Скачай его вручную (см. README.txt).' }

        $zip = Join-Path $env:TEMP $asset.name
        Say "Скачиваю $($asset.name) ($([math]::Round($asset.size / 1KB)) КБ)..."
        Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zip -Headers $headers -UseBasicParsing
        Expand-Archive -Path $zip -DestinationPath $GamePath -Force
        Remove-Item $zip -Force
        Say 'BepInEx установлен.' Green
    }

    $plugins = Join-Path $GamePath 'BepInEx\plugins'
    New-Item -ItemType Directory -Path $plugins -Force | Out-Null
    Copy-Item $plugin $plugins -Force
    Say 'BossHPBar.dll скопирован в BepInEx\plugins.' Green
    Say ''
    Say 'Готово! Запускай Cuphead как обычно через Steam.' Green
    Say 'Полоса появится в бою с боссом. Проверка: в BepInEx\LogOutput.log строка "Boss HP Bar loaded".'
} catch {
    Say ''
    Say "Ошибка: $($_.Exception.Message)" Red
}
