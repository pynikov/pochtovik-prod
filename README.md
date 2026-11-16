<p align="center"><img src="docs/assets/product-mark.svg" width="112" alt="Почтовый архив — значок почты"></p>
<h1 align="center">Почтовый архив</h1>
<p align="center"><strong>Письма · Поиск · Вложения · Локальный архив</strong></p>
<p align="center"><strong>Версия 2.3.0</strong> · Почтовый клиент и архив для Windows x64</p>
<p align="center"><a href="https://github.com/pynikov/pochtovik-prod/releases/tag/v2.3.0">📦 <strong>Скачать для Windows x64</strong></a> · <a href="docs/DEVELOPMENT.md">🛠️ <strong>Собрать программу</strong></a> · <a href="docs/INDEX.md">📖 <strong>Документация</strong></a></p>

<a id="sections"></a>

### Разделы

<table align="center" width="100%">
<tr>
<td align="center" width="250"><a href="#overview"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/01-mobile.svg"><img src="docs/assets/menu/01.svg" width="160" alt="📌 Описание приложения"></picture></a></td>
<td align="center" width="250"><a href="#screens"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/02-mobile.svg"><img src="docs/assets/menu/02.svg" width="160" alt="💻 Основные экраны"></picture></a></td>
<td align="center" width="250"><a href="#architecture"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/03-mobile.svg"><img src="docs/assets/menu/03.svg" width="160" alt="🧭 Архитектура"></picture></a></td>
<td align="center" width="250"><a href="#structure"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/04-mobile.svg"><img src="docs/assets/menu/04.svg" width="160" alt="📂 Структура проекта"></picture></a></td>
</tr>
<tr>
<td align="center" width="250"><a href="#features"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/05-mobile.svg"><img src="docs/assets/menu/05.svg" width="160" alt="✉️ Работа с письмами"></picture></a></td>
<td align="center" width="250"><a href="#technologies"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/06-mobile.svg"><img src="docs/assets/menu/06.svg" width="160" alt="🧰 Технологии"></picture></a></td>
<td align="center" width="250"><a href="#database"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/07-mobile.svg"><img src="docs/assets/menu/07.svg" width="160" alt="💾 Данные и связи"></picture></a></td>
<td align="center" width="250"><a href="#installation"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/08-mobile.svg"><img src="docs/assets/menu/08.svg" width="160" alt="🛠️ Установка и обновление"></picture></a></td>
</tr>
<tr>
<td align="center" width="250"><a href="#security"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/09-mobile.svg"><img src="docs/assets/menu/09.svg" width="160" alt="🔐 Защита и сохранность"></picture></a></td>
<td align="center" width="250"><a href="#development"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/10-mobile.svg"><img src="docs/assets/menu/10.svg" width="160" alt="🔧 Разработка и сопровождение"></picture></a></td>
<td align="center" width="250"><a href="#history"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/11-mobile.svg"><img src="docs/assets/menu/11.svg" width="160" alt="🕘 История изменений"></picture></a></td>
<td align="center" width="250"><a href="docs/INDEX.md"><picture><source media="(max-width:600px)" srcset="docs/assets/menu/12-mobile.svg"><img src="docs/assets/menu/12.svg" width="160" alt="📚 Документация"></picture></a></td>
</tr>
</table>

---

<a id="overview"></a>

## 📌 Описание приложения

**Почтовый архив** сохраняет переписку на компьютере и помогает найти нужное письмо, прочитать его, сохранить вложение и ответить. Программа подходит для личной и рабочей почты: несколько ящиков доступны в одном окне, сохранённые письма можно читать без подключения к серверу.

**Рабочий путь:** подключить ящик или импортировать файлы → сохранить письма → найти и прочитать → разложить по папкам, ответить или экспортировать. При необходимости подтверждённые сохранённые письма можно удалить с IMAP-сервера после создания и проверки полной резервной копии.

<p align="center"><a href="docs/assets/workflow.svg"><picture><source media="(max-width:600px)" srcset="docs/assets/mobile/workflow.svg"><img src="docs/assets/workflow.svg" width="1000" alt="Рабочий путь: подключение, хранение, чтение, ответ и экспорт"></picture></a></p>
<table width="100%"><thead><tr><th align="left" width="330">Направление</th><th align="left" width="670">Что получает пользователь</th></tr></thead><tbody>
<tr><td>Получение и импорт</td><td>IMAP и POP3; EML, MBOX/Thunderbird, MSG; PST через классический Outlook.</td></tr>
<tr><td>Общий список</td><td>Входящие всех ящиков; остальные папки открываются отдельно.</td></tr>
<tr><td>Чтение и поиск</td><td>Полнотекстовый поиск, HTML и текст, вложения и исходные письма.</td></tr>
<tr><td>Порядок</td><td>Локальные папки, непрочитанные, избранное, теги, цвет и правила.</td></tr>
<tr><td>Переписка</td><td>SMTP, ответ, пересылка, подписи, черновики и контакты.</td></tr>
<tr><td>Хранение</td><td>Локальный архив, файлы ящиков, проверенная копия перед очисткой сервера.</td></tr>
</tbody></table>

Доступ определяется пользователем Windows и доступом к файлам. Для получения, отправки и внешних картинок нужна сеть; чтение сохранённых писем и поиск работают локально. [Все функции и ограничения](docs/USER_GUIDE.md).
<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="screens"></a>

## 💻 Основные экраны

Оригинальные экраны версии 2.3.0 от 15.11.2026. Везде использованы вымышленные данные; это нативная программа Windows, HTML показан отдельным фрагментом области чтения. [Полный каталог: 19 снимков](docs/SCREENSHOTS.md) · [Карта окон и состояний](docs/UI_MAP.md).

<details>
<summary><strong>💻 Список входящих</strong></summary>

Компактный список с тестовым письмом. Роль: локальный пользователь Windows.

<p align="center"><a href="screenshots/2.3.0/mail-list.png"><img src="screenshots/2.3.0/mail-list.png" width="900" alt="Список входящих: Компактный список с тестовым письмом"></a></p>
</details>
<details>
<summary><strong>💻 HTML-предпросмотр</strong></summary>

Встроенное и внешнее тестовые изображения, фрагмент области чтения. Роль: локальный пользователь Windows.

<p align="center"><a href="screenshots/2.3.0/html.png"><img src="screenshots/2.3.0/html.png" width="900" alt="HTML-предпросмотр: Встроенное и внешнее тестовые изображения, фрагмент области чтения"></a></p>
</details>
<details>
<summary><strong>💻 Редактор отправки</strong></summary>

Тестовые адресаты, без реальной отправки. Роль: локальный пользователь Windows.

<p align="center"><a href="screenshots/2.3.0/compose-filled.png"><img src="screenshots/2.3.0/compose-filled.png" width="900" alt="Редактор отправки: Тестовые адресаты, без реальной отправки"></a></p>
</details>
<details>
<summary><strong>💻 Аналитика с данными</strong></summary>

Тестовые письма и распределение по периодам. Роль: локальный пользователь Windows.

<p align="center"><a href="screenshots/2.3.0/analytics-filled.png"><img src="screenshots/2.3.0/analytics-filled.png" width="900" alt="Аналитика с данными: Тестовые письма и распределение по периодам"></a></p>
</details>
<details>
<summary><strong>💻 Настройки ящика</strong></summary>

Тестовый IMAP-аккаунт, пароль скрыт. Роль: локальный пользователь Windows.

<p align="center"><a href="screenshots/2.3.0/account.png"><img src="screenshots/2.3.0/account.png" width="900" alt="Настройки ящика: Тестовый IMAP-аккаунт, пароль скрыт"></a></p>
</details>
<details>
<summary><strong>💻 Узкое окно</strong></summary>

Тестовый список в окне 660 px. Роль: локальный пользователь Windows.

<p align="center"><a href="screenshots/2.3.0/small-window.png"><img src="screenshots/2.3.0/small-window.png" width="900" alt="Узкое окно: Тестовый список в окне 660 px"></a></p>
</details>

<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="architecture"></a>

## 🧭 Архитектура приложения

<p align="center"><a href="docs/assets/product.svg"><picture><source media="(max-width:600px)" srcset="docs/assets/mobile/product.svg"><img src="docs/assets/product.svg" width="1000" alt="Пользователь Windows, локальные модули и внешние почтовые сервисы"></picture></a></p>
<p align="center"><a href="docs/assets/components.svg"><picture><source media="(max-width:600px)" srcset="docs/assets/mobile/components.svg"><img src="docs/assets/components.svg" width="1000" alt="Каталог SQLite, оригиналы, зеркала ящиков и проверенная очистка"></picture></a></p>

WinForms отвечает за основное окно и редакторы; Edge WebView2 — только за HTML-письмо. Получение и отправка обращаются к вашим почтовым серверам. Собственного веб-сервера и удалённого API у программы нет.

<table width="100%"><thead><tr><th align="left" width="330">Компонент</th><th align="left" width="670">Задача</th></tr></thead><tbody>
<tr><td>Интерфейс</td><td>Папки, список, просмотр, редакторы, прогресс и отмена.</td></tr>
<tr><td>Почтовые операции</td><td>Получение IMAP/POP3, SMTP, импорт файлов и PST через Outlook COM.</td></tr>
<tr><td>Хранилище</td><td>Общий каталог SQLite, FTS5, оригиналы и файлы ящиков.</td></tr>
<tr><td>Очистка сервера</td><td>Проверенный снимок, сверка UID и удаление только подтверждённых писем.</td></tr>
</tbody></table>

[Полный состав компонентов и потоков](docs/ARCHITECTURE.md). Отдельной службы и автоматического расписания синхронизации нет.
<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="structure"></a>

## 📂 Структура репозитория

<p align="center"><a href="docs/assets/structure.svg"><picture><source media="(max-width:600px)" srcset="docs/assets/mobile/structure.svg"><img src="docs/assets/structure.svg" width="1000" alt="Состав ветки main: исходники, документация, снимки и инструменты проверки"></picture></a></p>
<table width="100%"><thead><tr><th align="left" width="330">Каталог</th><th align="left" width="670">Назначение</th></tr></thead><tbody>
<tr><td><code>src/</code></td><td>C#-приложение, встроенные проверки, знак и сценарий сборки.</td></tr>
<tr><td><code>docs/</code></td><td>Инструкции, схемы, модель данных и полные реестры.</td></tr>
<tr><td><code>screenshots/2.3.0/</code></td><td>Оригинальные экраны с вымышленными данными.</td></tr>
<tr><td><code>tools/ · tests/ · .github/</code></td><td>Генераторы документации, проверки и GitHub Actions.</td></tr>
<tr><td><code>Лицензии/ · NOTICE</code></td><td>Уведомления компонентов и сведения об авторстве.</td></tr>
</tbody></table>
<details>
<summary><strong>📂 Полное дерево и назначение каждого файла</strong></summary>

[Все каталоги и точные количества](docs/STRUCTURE.md) · [Каждый файл](docs/FILE_CATALOG.md) · [Машинный реестр](docs/REPOSITORY_INVENTORY.json).

Учитываются Git-файлы ветки `main`. Корень указан отдельно; прямые и рекурсивные количества различены. Базы, письма, пароли, EXE, кеши и результаты тестов в Git не входят.
</details>

<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="features"></a>

## ✉️ Работа с письмами

<table width="100%"><thead><tr><th align="left" width="330">Задача</th><th align="left" width="670">Действие и результат</th></tr></thead><tbody>
<tr><td>Найти письмо</td><td>Текст, отправитель, тема, даты, вложения; точный email через контекстное меню.</td></tr>
<tr><td>Прочитать</td><td>HTML с картинками или текст; отдельные индикаторы вложения и прочтения.</td></tr>
<tr><td>Выбрать несколько</td><td>Чекбоксы, текущая страница либо все найденные на всех страницах.</td></tr>
<tr><td>Отметить прочтение</td><td>Кнопки, Ctrl+Q / Ctrl+U, «Прочитать все» в текущей области.</td></tr>
<tr><td>Разложить</td><td>Локальная папка своего ящика, избранное, теги, цвет и правила.</td></tr>
<tr><td>Удалить локально</td><td>В «Удалённые», восстановить либо удалить навсегда после подтверждения.</td></tr>
<tr><td>Сохранить</td><td>Вложение, EML, исходный MSG, копирование текста, аналитика CSV.</td></tr>
<tr><td>Ответить</td><td>Новое письмо, ответ, пересылка, подпись, черновики, общий и личный справочник.</td></tr>
</tbody></table>
<details>
<summary><strong>✉️ Получение и очистка IMAP</strong></summary>

«Синхронизация» получает почту выбранного ящика. «Скачать и очистить всё» последовательно обрабатывает все IMAP-ящики независимо от выделения.

Загрузка → сохранение → полная резервная копия → проверка → удаление подтверждённых UID → контрольная синхронизация. Нужны подтверждение и UIDPLUS. POP3 и локальные ящики не очищаются. Ошибка проверки не разрешает удаление соответствующего ящика. Отмена не возвращает уже удалённые серверные письма. [Подробный порядок](docs/USER_GUIDE.md#получение-и-очистка-сервера).
</details>
<details>
<summary><strong>✉️ Отправка и ограничения</strong></summary>

SMTP требует TLS 1.2+. Подтверждённая отправка сохраняется в локальных отправленных; серверная IMAP-папка автоматически не обновляется. При неизвестном результате автоматического повтора нет. OAuth2 и прямой OST-импорт не реализованы; PST требует классического Outlook. [Полный каталог команд](docs/USER_GUIDE.md).
</details>

<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="technologies"></a>

## 🧰 Технологии разработки

<p align="center"><a href="docs/assets/technologies.svg"><img src="docs/assets/technologies.svg" width="1000" alt="C#, .NET, SQLite, Windows; Git и GitHub как средства разработки"></a></p>
<table width="100%"><thead><tr><th align="left" width="250">Технология / компонент</th><th align="left" width="450">Версия</th><th align="left" width="300">Применение</th></tr></thead><tbody>
<tr><td>C# / .NET</td><td>10.0.14 runtime</td><td>WinForms; самостоятельная Windows x64-публикация.</td></tr>
<tr><td>SDK .NET</td><td>10.0.404</td><td>Сборка и публикация, пользователю не нужен.</td></tr>
<tr><td>Microsoft.Web.WebView2</td><td>1.0.4314.35</td><td>HTML-предпросмотр; нужен отдельный WebView2 Runtime.</td></tr>
<tr><td>MailKit / MimeKit</td><td>4.18.2</td><td>IMAP, POP3, SMTP и MIME.</td></tr>
<tr><td>Microsoft.Data.Sqlite</td><td>10.0.14</td><td>SQLite и полнотекстовый индекс FTS5.</td></tr>
<tr><td>MsgReader</td><td>6.2.0</td><td>Импорт Outlook MSG.</td></tr>
<tr><td>HtmlAgilityPack</td><td>1.13.1</td><td>Разбор и очистка HTML.</td></tr>
</tbody></table>
<details>
<summary><strong>🧰 Все пакеты и лицензии</strong></summary>

[Полный список: 18 пакетов](docs/DEPENDENCIES.md) · [Машинный состав](docs/DEPENDENCIES.json) · [Уведомления](Лицензии/). Прямые версии заданы в проекте; отдельного NuGet lock-файла нет.

Локальные логотипы Devicon: MIT; закреплённая редакция и [источники графики](docs/ASSET_SOURCES.md). Git/GitHub — средства разработки, Python — только документация.
</details>

<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="database"></a>

## 💾 Данные и связи

<p align="center"><a href="docs/assets/er.svg"><picture><source media="(max-width:600px)" srcset="docs/assets/mobile/er.svg"><img src="docs/assets/er.svg" width="1000" alt="Основные физические и логические связи SQLite; полный состав в каталоге"></picture></a></p>

Общий каталог содержит 18 таблиц SQLite: 13 обычных, одну виртуальную FTS5 и четыре внутренних таблицы индекса. Файл ящика содержит отдельную схему с BLOB-оригиналами. Обзор выше показывает основные связи, а не всю базу.

<table width="100%"><thead><tr><th align="left" width="330">Данные</th><th align="left" width="670">Расположение и назначение</th></tr></thead><tbody>
<tr><td>Общий архив</td><td><code>Данные/Архив/archive.sqlite</code>: настройки, письма, черновики, метки и индекс.</td></tr>
<tr><td>Оригиналы</td><td><code>objects/</code>: MIME/MSG; вложения хранятся внутри оригиналов.</td></tr>
<tr><td>Файлы ящиков</td><td><code>Ящики/mailbox-ID.sqlite</code>: поисковые записи и оригиналы BLOB, без пароля подключения.</td></tr>
<tr><td>Рабочие файлы</td><td><code>staging/</code>, <code>view.json</code>, <code>operations.log</code>.</td></tr>
<tr><td>Резервные снимки</td><td><code>Данные/Резервные копии/</code>: весь архив и журналы очистки.</td></tr>
</tbody></table>

[Полный каталог таблиц и столбцов](docs/DATABASE.md) · [Общая SQL-схема](docs/schema/main.sql) · [Схема файла ящика](docs/schema/mailbox.sql). Физические FK и логические ссылки различены. Для переноса нужен весь архив, а не одна база.
<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="installation"></a>

## 🛠️ Установка и перенос

1. Скачайте [portable-выпуск 2.3.0 для Windows x64](https://github.com/pynikov/pochtovik-prod/releases/tag/v2.3.0) либо [соберите из исходников](docs/DEVELOPMENT.md).
2. Разместите его в отдельной папке с правом записи и запустите.
3. В меню «Клиент» добавьте ящик или импортируйте письма.

В [Releases](https://github.com/pynikov/pochtovik-prod/releases/tag/v2.3.0) доступны portable ZIP, исходники и SHA256SUMS.txt. Для работы не нужны Git, SDK или Python; HTML использует Edge WebView2 Runtime. Для переноса закройте программу и скопируйте EXE и всю папку `Данные/Архив`. При обновлении заменяется только EXE, пользовательские данные сохраняются.

Полные снимки перед очисткой IMAP создаются каждый раз и автоматически не удаляются. Проверяйте их размер и храните нужные копии отдельно. [Установка, перенос и безопасное восстановление](docs/OPERATIONS.md).
<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="security"></a>

## 🔐 Защита и сохранность

Переписка хранится локально. Переносимый формат пароля является кодированием, а не шифрованием. В «Клиент → Безопасность» можно защитить пароли Windows DPAPI; после переноса на другой компьютер их потребуется ввести заново. Это не шифрует письма и базу. Старые резервные копии сохраняют прежний формат секретов.

HTML блокирует сценарии, формы, фреймы, локальные файлы и внешние CSS. Внешние картинки загружаются по HTTP/HTTPS и могут сообщить отправителю о просмотре. Локальное прочтение, перемещение и корзина не меняют сервер; отдельная очистка IMAP требует подтверждения.

[Авторство и источники](docs/ASSET_SOURCES.md) · [NOTICE](NOTICE) · [Работа с копиями](docs/OPERATIONS.md).
<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="development"></a>

## 🔧 Разработка и сопровождение

Исходники: [src](src/). Сборка: `src/Собрать.ps1`, .NET 10 SDK; результат — самостоятельный Windows x64 EXE. Данные пользователя и сборочные артефакты исключены из Git.

Встроенные проверки используют отдельные тестовые архивы и локальные почтовые/HTTP-серверы. Документационные проверки сверяют ссылки, графику, реестры и состав репозитория; они не подтверждают доставку почты или состояние рабочей базы.

[Сборка, все CLI-параметры и проверки](docs/DEVELOPMENT.md) · [Полный каталог компонентов](docs/FILE_CATALOG.md) · [GitHub Actions](.github/workflows/documentation.yml).
<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<a id="history"></a>

## 🕘 История изменений

<table width="100%"><thead><tr><th align="left" width="170">Версия</th><th align="left" width="200">Дата</th><th align="left" width="630">Изменения</th></tr></thead><tbody>
<tr><td>2.3.0</td><td>15.11.2026</td><td>HTML-картинки и стили, входящие всех ящиков, счётчики непрочитанных и исправления списка/импорта.</td></tr>
<tr><td>2.2.0</td><td>Не зафиксирована</td><td>Последовательное скачивание и проверенная очистка всех IMAP-ящиков.</td></tr>
<tr><td>2.1.0</td><td>Не зафиксирована</td><td>Единые заголовки, значок и улучшения редакторов.</td></tr>
<tr><td>2.0.1 / 2.0</td><td>Не зафиксирована</td><td>Прочтение, мини-клиент, отправка, контакты, правила и аналитика.</td></tr>
</tbody></table>

[Полная сохранённая история функций и редакций документации](docs/CHANGELOG.md).
<p align="right"><a href="#sections">↑ К разделам</a></p>

---

<!-- wdsr-attribution:start -->


<hr>

<p align="center">
  <strong><a href="https://wdsr.ru/">Создание сайтов WDSR.RU</a></strong><br>
  © 2026 Общество с ограниченной ответственностью «Веб Девелопмент Систем Рус»<br>
  <strong>ИНН</strong> 5043091883 &nbsp;·&nbsp; <strong>КПП</strong> 504301001 &nbsp;·&nbsp; <strong>ОГРН</strong> 1255000092995
</p>

<p align="center">
  Разработчик<br>
  <strong>Пыников Дмитрий Дмитриевич</strong> &nbsp;·&nbsp; <a href="https://t.me/pynikovdd">@pynikovdd</a>
</p>

<p align="center">
  <a href="https://vk.com/pynikovdd"><img src="docs/assets/wdsr/vk.svg" width="112" height="32" alt="ВКонтакте — @pynikovdd"></a>
  <a href="https://dzen.ru/pynikovdd"><img src="docs/assets/wdsr/dzen.svg" width="112" height="32" alt="Дзен — @pynikovdd"></a>
  <a href="https://t.me/pynikovdd"><img src="docs/assets/wdsr/telegram.svg" width="112" height="32" alt="Telegram — @pynikovdd"></a>
  <a href="https://max.ru/pynikovdd"><img src="docs/assets/wdsr/max.svg" width="112" height="32" alt="MAX — @pynikovdd"></a>
  <a href="https://x.com/pynikovdd"><img src="docs/assets/wdsr/x.svg" width="112" height="32" alt="X — @pynikovdd"></a>
  <a href="https://www.youtube.com/@pynikovdd"><img src="docs/assets/wdsr/youtube.svg" width="112" height="32" alt="YouTube — @pynikovdd"></a>
  <a href="https://rutube.ru/u/pynikovdd/"><img src="docs/assets/wdsr/rutube.svg" width="112" height="32" alt="RUTUBE — @pynikovdd"></a>
</p>

<p align="center"><a href="NOTICE">Сведения о правообладателе</a></p>


<!-- wdsr-attribution:end -->
