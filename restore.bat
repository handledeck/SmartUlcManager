@echo off
chcp 65001 >nul
setlocal EnableDelayedExpansion

REM ============================================================
REM  migrate.bat - перенос БД с удалённого PostgreSQL на локальный
REM  Версия: PostgreSQL 18
REM ============================================================

REM ---------- НАСТРОЙКИ ----------
set "PG_BIN=C:\Program Files\PostgreSQL\18\bin"

set "REMOTE_HOST=10.178.0.158"
set "REMOTE_PORT=5432"
set "REMOTE_USER=postgres"
set "REMOTE_DB=ctrl_mon_dev"

set "LOCAL_HOST=localhost"
set "LOCAL_PORT=5432"
set "LOCAL_USER=postgres"
set "LOCAL_DB=ctrl_mon_dev"

set "DUMP_DIR=%~dp0dumps"
set "LOG_DIR=%~dp0logs"
set "TMP_DIR=%~dp0tmp"
set "PARALLEL_JOBS=4"
REM ------------------------------

REM ---------- Служебные переменные ----------
for /f "tokens=2 delims==" %%I in ('wmic os get localdatetime /value') do set "DT=%%I"
call set "STAMP=%%DT:~0,4%%-%%DT:~4,2%%-%%DT:~6,2%%_%%DT:~8,2%%-%%DT:~10,2%%-%%DT:~12,2%%"
call set "DATE_ONLY=%%DT:~0,4%%-%%DT:~4,2%%-%%DT:~6,2%%"
call set "DUMP_FILE=%%DUMP_DIR%%\%%REMOTE_DB%%_%%DATE_ONLY%%.dump"
call set "LOG_FILE=%%LOG_DIR%%\migrate_%%STAMP%%.log"

if not exist "%DUMP_DIR%" mkdir "%DUMP_DIR%"
if not exist "%LOG_DIR%"  mkdir "%LOG_DIR%"
if not exist "%TMP_DIR%"  mkdir "%TMP_DIR%"

echo. > "%LOG_FILE%"
call :log "=== Migrate started at %STAMP% ==="

REM ---------- Меню ----------
if "%~1"=="" goto :menu
if /i "%~1"=="full"    goto :full
if /i "%~1"=="dump"    goto :dump_only
if /i "%~1"=="restore" goto :restore_only
if /i "%~1"=="check"   goto :check_only
goto :menu

:menu
cls
echo ============================================================
echo   Перенос БД PostgreSQL 18: %REMOTE_DB% -^> %LOCAL_DB%
echo ============================================================
echo.
echo   1. Полный цикл
echo   2. Только дамп
echo   3. Только восстановление
echo   4. Только проверка
echo   5. Выход
echo.
set /p "CHOICE=Выберите пункт [1-5]: "

if "%CHOICE%"=="1" goto :full
if "%CHOICE%"=="2" goto :dump_only
if "%CHOICE%"=="3" goto :restore_only
if "%CHOICE%"=="4" goto :check_only
if "%CHOICE%"=="5" exit /b 0
goto :menu

REM ============================================================
REM  ЗАПРОС ПАРОЛЕЙ
REM ============================================================
:ask_passwords
echo.
echo ============================================================
echo   Ввод паролей
echo ============================================================
echo.
set /p "REMOTE_PASS=Пароль удалённой БД: "
set /p "LOCAL_PASS=Пароль локальной БД: "

if "!REMOTE_PASS!"=="" (
    echo [X] Пароль удалённой БД не введён
    pause
    exit /b 1
)
if "!LOCAL_PASS!"=="" (
    echo [X] Пароль локальной БД не введён
    pause
    exit /b 1
)
echo   [+] Пароли приняты
exit /b 0

REM ============================================================
REM  ПОЛНЫЙ ЦИКЛ
REM ============================================================
:full
call :ask_passwords || goto :fail
call :check_env      || goto :fail
call :check_remote   || goto :fail
call :check_versions || goto :fail
call :do_dump        || goto :fail
call :verify_dump    || goto :fail
call :prepare_local  || goto :fail
call :do_restore     || goto :fail
call :verify_result  || goto :fail
goto :success

:dump_only
call :ask_passwords || goto :fail
call :check_env  || goto :fail
call :do_dump    || goto :fail
call :verify_dump|| goto :fail
goto :success

:restore_only
call :ask_passwords || goto :fail
call :check_env || goto :fail
if not exist "%DUMP_FILE%" (
    echo [!] Файл дампа не найден: %DUMP_FILE%
    set /p "DUMP_FILE=Путь к дампу: "
)
call :verify_dump   || goto :fail
call :prepare_local || goto :fail
call :do_restore    || goto :fail
call :verify_result || goto :fail
goto :success

:check_only
call :ask_passwords || goto :fail
call :check_env      || goto :fail
call :check_remote   || goto :fail
call :check_versions || goto :fail
goto :success

REM ============================================================
REM  ПРОВЕРКА ОКРУЖЕНИЯ
REM ============================================================
:check_env
echo.
echo [1/4] Проверка локального окружения (PostgreSQL 18)...
call :log "--- check_env ---"

call :check_tool "%PG_BIN%\pg_dump.exe"    || exit /b 1
call :check_tool "%PG_BIN%\pg_restore.exe" || exit /b 1
call :check_tool "%PG_BIN%\psql.exe"       || exit /b 1
call :check_tool "%PG_BIN%\createdb.exe"   || exit /b 1
call :check_tool "%PG_BIN%\dropdb.exe"     || exit /b 1
call :check_tool "%PG_BIN%\pg_isready.exe" || exit /b 1

"%PG_BIN%\pg_isready.exe" -h %LOCAL_HOST% -p %LOCAL_PORT% >nul 2>&1
if errorlevel 1 (
    echo   [X] Локальный PostgreSQL не отвечает
    call :log "ERROR: local PostgreSQL not ready"
    exit /b 1
)
echo   [+] Локальный PostgreSQL 18 доступен
call :log "local PostgreSQL 18 ready"
exit /b 0

:check_tool
if not exist "%~1" (
    echo   [X] Не найдено: %~1
    call :log "ERROR: not found %~1"
    exit /b 1
)
echo   [+] %~nx1
call :log "found %~nx1"
exit /b 0

REM ============================================================
REM  ПРОВЕРКА УДАЛЁННОГО СЕРВЕРА
REM ============================================================
:check_remote
echo.
echo [2/4] Проверка удалённого сервера %REMOTE_HOST%...
call :log "--- check_remote ---"

ping -n 1 -w 2000 %REMOTE_HOST% >nul 2>&1
if errorlevel 1 (
    echo   [X] Хост %REMOTE_HOST% не пингуется
    call :log "ERROR: ping failed"
    exit /b 1
)
echo   [+] Хост пингуется

set "PGPASSWORD=!REMOTE_PASS!"
"%PG_BIN%\psql.exe" -h %REMOTE_HOST% -p %REMOTE_PORT% -U %REMOTE_USER% -d %REMOTE_DB% -c "SELECT 1;" > "%TMP_DIR%\remote_out.txt" 2> "%TMP_DIR%\remote_err.txt"
set "PGPASSWORD="

if errorlevel 1 goto :remote_fail

del "%TMP_DIR%\remote_out.txt" "%TMP_DIR%\remote_err.txt" >nul 2>&1
echo   [+] Подключение к %REMOTE_DB% успешно
call :log "remote DB reachable"
exit /b 0

:remote_fail
echo   [X] Не удалось подключиться к %REMOTE_DB%
echo   --- stdout ---
type "%TMP_DIR%\remote_out.txt"
echo   --- stderr ---
type "%TMP_DIR%\remote_err.txt"
echo   ---------------
call :log "ERROR: cannot connect to remote DB"
type "%TMP_DIR%\remote_err.txt" >> "%LOG_FILE%"
exit /b 1

REM ============================================================
REM  ПРОВЕРКА ВЕРСИЙ
REM ============================================================
:check_versions
echo.
echo [3/4] Проверка совместимости версий...
call :log "--- check_versions ---"

for /f "tokens=3" %%V in ('"%PG_BIN%\pg_dump.exe" --version') do set "V_DUMP=%%V"
for /f "tokens=3" %%V in ('"%PG_BIN%\pg_restore.exe" --version') do set "V_RESTORE=%%V"
for /f "tokens=3" %%V in ('"%PG_BIN%\psql.exe" --version') do set "V_PSQL=%%V"

echo   pg_dump:    !V_DUMP!
echo   pg_restore: !V_RESTORE!
echo   psql:       !V_PSQL!
call :log "pg_dump=!V_DUMP! pg_restore=!V_RESTORE! psql=!V_PSQL!"

set "PGPASSWORD=!REMOTE_PASS!"
"%PG_BIN%\psql.exe" -h %REMOTE_HOST% -p %REMOTE_PORT% -U %REMOTE_USER% -d %REMOTE_DB% -tAc "SHOW server_version;" > "%TMP_DIR%\pgver.txt" 2>nul
set "PGPASSWORD="
set /p V_REMOTE=<"%TMP_DIR%\pgver.txt"
del "%TMP_DIR%\pgver.txt" >nul 2>&1
echo   remote:     !V_REMOTE!
call :log "remote server=!V_REMOTE!"

for /f "tokens=1 delims=." %%A in ("!V_DUMP!")   do set "M_DUMP=%%A"
for /f "tokens=1 delims=." %%A in ("!V_REMOTE!") do set "M_REMOTE=%%A"

if "!M_DUMP!"=="" set "M_DUMP=0"
if "!M_REMOTE!"=="" set "M_REMOTE=0"

if !M_DUMP! LSS !M_REMOTE! (
    echo   [!] pg_dump старее сервера. Возможны проблемы.
    call :log "WARN: pg_dump older than server"
) else (
    echo   [+] Версии совместимы (pg_dump !M_DUMP! ^>= server !M_REMOTE!)
    call :log "versions compatible"
)
exit /b 0

REM ============================================================
REM  ДАМП
REM ============================================================
:do_dump
echo.
echo [4/4] Создание дампа...
call :log "--- do_dump ---"

if exist "%DUMP_FILE%" (
    echo   [!] Файл %DUMP_FILE% уже существует
    set /p "OVER=Перезаписать? [y/N]: "
    if /i not "!OVER!"=="y" (
        echo   Отменено.
        exit /b 1
    )
    del "%DUMP_FILE%"
)

echo   Дамп %REMOTE_DB% -^> %DUMP_FILE%
call :log "pg_dump start"
set "PGPASSWORD=!REMOTE_PASS!"
"%PG_BIN%\pg_dump.exe" -h %REMOTE_HOST% -p %REMOTE_PORT% -U %REMOTE_USER% -d %REMOTE_DB% -Fc -b -v -f "%DUMP_FILE%" >>"%LOG_FILE%" 2>&1
set "PGPASSWORD="
if errorlevel 1 (
    echo   [X] pg_dump завершился с ошибкой. Смотрите лог: %LOG_FILE%
    call :log "ERROR: pg_dump failed"
    exit /b 1
)
echo   [+] Дамп создан
call :log "pg_dump done"
exit /b 0

REM ============================================================
REM  ПРОВЕРКА ДАМПА
REM ============================================================
:verify_dump
echo.
echo Проверка дампа...
call :log "--- verify_dump ---"

if not exist "%DUMP_FILE%" (
    echo   [X] Файл дампа не существует: %DUMP_FILE%
    call :log "ERROR: dump file not found"
    exit /b 1
)

for %%F in ("%DUMP_FILE%") do set "SZ=%%~zF"
if "%SZ%"=="0" (
    echo   [X] Файл дампа пустой
    call :log "ERROR: dump file empty"
    exit /b 1
)
echo   [+] Размер дампа: %SZ% байт

"%PG_BIN%\pg_restore.exe" -l "%DUMP_FILE%" > "%TMP_DIR%\dumplist.txt" 2> "%TMP_DIR%\dumperr.txt"
if errorlevel 1 (
    echo   [X] pg_restore -l упал
    type "%TMP_DIR%\dumperr.txt"
    call :log "pg_restore -l failed"
    exit /b 1
)

for /f %%C in ('find /c /v "" ^< "%TMP_DIR%\dumplist.txt"') do set "OBJ=%%C"
del "%TMP_DIR%\dumplist.txt" "%TMP_DIR%\dumperr.txt" >nul 2>&1
echo   [+] Объектов в дампе: %OBJ%
call :log "dump valid, objects=%OBJ%"
exit /b 0

REM ============================================================
REM  ПОДГОТОВКА ЛОКАЛЬНОЙ БД
REM ============================================================
:prepare_local
echo.
echo Подготовка локальной БД %LOCAL_DB%...
call :log "--- prepare_local ---"

set "PGPASSWORD=!LOCAL_PASS!"
"%PG_BIN%\psql.exe" -h %LOCAL_HOST% -p %LOCAL_PORT% -U %LOCAL_USER% -lqt 2>nul | findstr /r /c:"^ *%LOCAL_DB% " >nul
if not errorlevel 1 (
    echo   [!] Локальная БД %LOCAL_DB% уже существует
    echo       1. Удалить и создать заново
    echo       2. Восстановить в другое имя
    echo       3. Отмена
    set /p "ACT=Выбор [1-3]: "
    if "!ACT!"=="1" (
        call :log "drop existing local DB"
        "%PG_BIN%\psql.exe" -h %LOCAL_HOST% -p %LOCAL_PORT% -U %LOCAL_USER% -c "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname='%LOCAL_DB%' AND pid<>pg_backend_pid();" >>"%LOG_FILE%" 2>&1
        "%PG_BIN%\dropdb.exe" -h %LOCAL_HOST% -p %LOCAL_PORT% -U %LOCAL_USER% %LOCAL_DB% >>"%LOG_FILE%" 2>&1
        if errorlevel 1 (
            echo   [X] Не удалось удалить БД
            set "PGPASSWORD="
            exit /b 1
        )
    ) else if "!ACT!"=="2" (
        set /p "LOCAL_DB=Новое имя БД: "
    ) else (
        echo   Отменено.
        set "PGPASSWORD="
        exit /b 1
    )
)

echo   Создание %LOCAL_DB%...
"%PG_BIN%\createdb.exe" -h %LOCAL_HOST% -p %LOCAL_PORT% -U %LOCAL_USER% -E UTF8 -T template0 %LOCAL_DB% >>"%LOG_FILE%" 2>&1
set "PGPASSWORD="
if errorlevel 1 (
    echo   [X] Не удалось создать БД %LOCAL_DB%
    call :log "ERROR: createdb failed"
    exit /b 1
)
echo   [+] БД %LOCAL_DB% создана
call :log "local DB ready"
exit /b 0

REM ============================================================
REM  ВОССТАНОВЛЕНИЕ
REM ============================================================
:do_restore
echo.
echo Восстановление в %LOCAL_DB%...
call :log "--- do_restore ---"

set "PGPASSWORD=!LOCAL_PASS!"
"%PG_BIN%\pg_restore.exe" -h %LOCAL_HOST% -p %LOCAL_PORT% -U %LOCAL_USER% -d %LOCAL_DB% -v --no-owner -j %PARALLEL_JOBS% "%DUMP_FILE%" >>"%LOG_FILE%" 2>&1
set "PGPASSWORD="

if errorlevel 1 (
    echo   [!] pg_restore завершился с предупреждениями
    echo       Проверьте лог: %LOG_FILE%
    call :log "WARN: pg_restore returned non-zero"
) else (
    echo   [+] Восстановление завершено
    call :log "pg_restore done"
)
exit /b 0

:verify_result
echo.
echo Проверка результата...
call :log "--- verify_result ---"

set "PGPASSWORD=!LOCAL_PASS!"

for /f %%C in ('"%PG_BIN%\psql.exe" -h %LOCAL_HOST% -p %LOCAL_PORT% -U %LOCAL_USER% -d %LOCAL_DB% -tAc "SELECT count(*) FROM information_schema.tables WHERE table_schema='public';" 2^>nul') do set "TABLES=%%C"
echo   [+] Таблиц в public: !TABLES!
call :log "tables=!TABLES!"

for /f %%C in ('"%PG_BIN%\psql.exe" -h %LOCAL_HOST% -p %LOCAL_PORT% -U %LOCAL_USER% -d %LOCAL_DB% -tAc "SELECT count(*) FROM pg_constraint WHERE contype='f';" 2^>nul') do set "FKS=%%C"
echo   [+] Внешних ключей: !FKS!
call :log "fks=!FKS!"

for /f %%C in ('"%PG_BIN%\psql.exe" -h %LOCAL_HOST% -p %LOCAL_PORT% -U %LOCAL_USER% -d %LOCAL_DB% -tAc "SELECT pg_size_pretty(pg_database_size('%LOCAL_DB%'));" 2^>nul') do set "SIZE=%%C"
echo   [+] Размер БД: !SIZE!
call :log "size=!SIZE!"

set "PGPASSWORD="

if "!TABLES!"=="0" (
    echo   [!] Восстановлено 0 таблиц - что-то пошло не так
    call :log "WARN: 0 tables restored"
)
exit /b 0

REM ============================================================
REM  ИТОГИ
REM ============================================================
:success
echo.
echo ============================================================
echo   ГОТОВО (PostgreSQL 18)
echo ============================================================
echo   Дамп:  %DUMP_FILE%
echo   Лог:   %LOG_FILE%
echo.
call :log "=== SUCCESS ==="
pause
exit /b 0

:fail
echo.
echo ============================================================
echo   ОШИБКА
echo ============================================================
echo   Смотрите лог: %LOG_FILE%
echo.
call :log "=== FAILED ==="
pause
exit /b 1

:log
echo [%TIME%] %~1>>"%LOG_FILE%"
exit /b 0