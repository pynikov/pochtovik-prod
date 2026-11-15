# Компоненты и потоки данных

[Индекс](INDEX.md) · [Базы данных](DATABASE.md) · [Сборка](DEVELOPMENT.md)

Почтовый архив — один Windows-процесс с нативными формами WinForms. Только область HTML-письма использует Edge WebView2. Основной интерфейс, настройки и редакторы не являются веб-страницами. Встроенного веб-сервера и собственного удалённого API нет.

<table width="100%"><thead><tr><th align="left" width="250">Слой</th><th align="left" width="450">Компоненты</th><th align="left" width="300">Ответственность</th></tr></thead><tbody>
<tr><td>Запуск</td><td><code>Program</code>, <code>AppBrand</code></td><td>Выбор архива, один процесс на архив, заголовки и значок</td></tr>
<tr><td>Интерфейс</td><td><code>MainForm</code>, <code>ClientMain</code>, <code>AllMailboxMain</code>, диалоги</td><td>Папки, списки, действия, прогресс и отмена</td></tr>
<tr><td>Почта</td><td><code>SyncService</code>, <code>ImportService</code>, <code>SendingService</code></td><td>Получение, импорт, отправка</td></tr>
<tr><td>Проверенная очистка</td><td><code>AllMailboxCleanup</code>, <code>ServerCleanupService</code></td><td>Последовательные ящики, снимок, проверка, удаление UID</td></tr>
<tr><td>Хранилище</td><td><code>ArchiveStore</code>, <code>ClientStore</code>, <code>MailActions</code>, <code>ReadState</code></td><td>SQLite, поиск FTS5, локальные статусы и размещение</td></tr>
<tr><td>Файлы ящиков</td><td><code>MailboxFiles</code></td><td>Переносимые зеркала с оригиналами BLOB и проверкой актуальности</td></tr>
<tr><td>HTML</td><td><code>SafeMailHtml</code>, <code>SafeHtmlView</code></td><td>Очистка MIME/HTML, встроенные картинки, безопасная изолированная навигация</td></tr>
<tr><td>Сеть</td><td><code>NetworkIO</code>, MailKit</td><td>TLS, отмена и контроль сетевого простоя</td></tr>
</tbody></table>


## Обмен и границы

<table width="100%"><thead><tr><th align="left" width="250">Поток</th><th align="left" width="450">Данные и направление</th><th align="left" width="300">Условие</th></tr></thead><tbody>
<tr><td>Получение</td><td>Почтовый сервер → MailKit → каталог и оригиналы</td><td>IMAP или POP3, по запросу пользователя</td></tr>
<tr><td>Зеркало</td><td>Общий каталог + <code>objects</code> → <code>mailbox-ID.sqlite</code></td><td>Актуальность определяется ревизией; при несовпадении поиск идёт через общий каталог</td></tr>
<tr><td>Локальное действие</td><td>Пользователь → состояния/метки/размещение SQLite</td><td>Прочтение и перенос не меняют серверные папки</td></tr>
<tr><td>HTML</td><td>MIME → безопасная разметка → WebView2</td><td>Документ отдаётся из памяти; CID заменяются встроенными данными</td></tr>
<tr><td>Внешняя картинка</td><td>WebView2 → HTTP/HTTPS-источник изображения</td><td>Нужна сеть; скрипты, формы и внешние CSS отключены</td></tr>
<tr><td>Отправка</td><td>Редактор → SMTP/TLS → результат и локальные отправленные</td><td>Неизвестный результат не повторяется автоматически</td></tr>
<tr><td>Очистка</td><td>Полный архив → проверенный снимок → IMAP UIDPLUS</td><td>Только после проверки, с явным подтверждением</td></tr>
<tr><td>Импорт PST</td><td>Копия PST → Outlook COM → MSG/MIME → архив</td><td>Классический Outlook в Windows</td></tr>
</tbody></table>


## Фоновая работа

Синхронизация, импорт, отправка и обновление зеркал выполняются задачами внутри процесса. Пользователь запускает их кнопками; отдельной службы, cron, systemd, постоянного демона и расписания нет. Mutex ограничивает повторный запуск на одном архиве. Операция блокирует конфликтующие команды интерфейса и предоставляет отмену; уже завершённые изменения не превращаются в общую откатываемую транзакцию.

В опубликованном EXE .NET упакован вместе с программой, WebView2 Runtime устанавливается отдельно. GitHub, Python, SVG-генератор и документационный CI нужны сопровождению репозитория и не входят в рабочий путь пользователя.
