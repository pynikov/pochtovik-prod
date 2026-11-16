# Локальные базы и форматы данных

[Индекс](INDEX.md) · [Архитектура](ARCHITECTURE.md)

Общая база — `Данные/Архив/archive.sqlite`. Версия схемы `PRAGMA user_version=5`. Файлы `Ящики/mailbox-ID.sqlite` — зеркала отдельного ящика со схемой `mirror_meta.schema=5`. Общая база содержит настройки и записи, зеркала — поисковые данные и оригиналы BLOB; поле `accounts.secret` в зеркале пустое. Одно зеркало не заменяет полный архив и настройки SMTP.

## Общая база

18 таблиц SQLite: 13 обычных, 1 виртуальная FTS5 и 4 внутренних таблицы FTS5. [Полная пустая схема](schema/main.sql).

<table width="100%"><thead><tr><th width="250" align="left">Таблица</th><th width="250" align="left">Столбцов</th><th width="500" align="left">Назна<wbr>чение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>account_<wbr>revisi<wbr>ons</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Версии измене<wbr>ний для проверки актуа<wbr>льности зеркал</td></tr>
<tr><td align="left" valign="top" width="25%"><code>accounts</code></td><td align="right" valign="top" width="25%">8</td><td align="left" valign="top" width="50%">Настро<wbr>йки подклю<wbr>чения и учётные данные в общей базе</td></tr>
<tr><td align="left" valign="top" width="25%"><code>client_<wbr>prefe<wbr>rences</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Настро<wbr>йки клиента и политика защиты паролей</td></tr>
<tr><td align="left" valign="top" width="25%"><code>contacts</code></td><td align="right" valign="top" width="25%">5</td><td align="left" valign="top" width="50%">Общий и отде<wbr>льные справо<wbr>чники конта<wbr>ктов</td></tr>
<tr><td align="left" valign="top" width="25%"><code>drafts</code></td><td align="right" valign="top" width="25%">11</td><td align="left" valign="top" width="50%">Черно<wbr>вики и состоя<wbr>ния отправки</td></tr>
<tr><td align="left" valign="top" width="25%"><code>folders</code></td><td align="right" valign="top" width="25%">7</td><td align="left" valign="top" width="50%">Папки сервера и лока<wbr>льные папки; display_<wbr>name не меняет серве<wbr>рный путь</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_<wbr>fts</code></td><td align="right" valign="top" width="25%">4</td><td align="left" valign="top" width="50%">Виртуа<wbr>льный полно<wbr>тексто<wbr>вый индекс писем</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_<wbr>fts_<wbr>config</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Внутре<wbr>нняя таблица индекса FTS5; обслу<wbr>живается SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_<wbr>fts_<wbr>data</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Внутре<wbr>нняя таблица индекса FTS5; обслу<wbr>живается SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_<wbr>fts_<wbr>docsize</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Внутре<wbr>нняя таблица индекса FTS5; обслу<wbr>живается SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_<wbr>fts_<wbr>idx</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">Внутре<wbr>нняя таблица индекса FTS5; обслу<wbr>живается SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_<wbr>rules</code></td><td align="right" valign="top" width="25%">6</td><td align="left" valign="top" width="50%">Правила лока<wbr>льного переме<wbr>щения</td></tr>
<tr><td align="left" valign="top" width="25%"><code>message_<wbr>locati<wbr>ons</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">Текущее лока<wbr>льное разме<wbr>щение; исходная папка сообще<wbr>ния сохра<wbr>няется</td></tr>
<tr><td align="left" valign="top" width="25%"><code>message_<wbr>marks</code></td><td align="right" valign="top" width="25%">4</td><td align="left" valign="top" width="50%">Избра<wbr>нное, теги и цвет</td></tr>
<tr><td align="left" valign="top" width="25%"><code>message_<wbr>states</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Лока<wbr>льный статус прочте<wbr>ния</td></tr>
<tr><td align="left" valign="top" width="25%"><code>messages</code></td><td align="right" valign="top" width="25%">12</td><td align="left" valign="top" width="50%">Поиско<wbr>вый каталог и путь исхо<wbr>дного письма</td></tr>
<tr><td align="left" valign="top" width="25%"><code>sender_<wbr>settings</code></td><td align="right" valign="top" width="25%">9</td><td align="left" valign="top" width="50%">SMTP, адрес отпра<wbr>вителя и подпись</td></tr>
<tr><td align="left" valign="top" width="25%"><code>source_<wbr>files</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">Соотве<wbr>тствие исхо<wbr>дного MSG/<wbr>MIME ключу импорта</td></tr>
</tbody></table>
<details>
<summary><strong>account_revisions · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>account_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>revision</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>accounts · 8 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>name</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>protocol</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>host</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>port</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>security</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>login</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>secret</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>client_preferences · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>key</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>value</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>contacts · 5 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>name</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>email</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>notes</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>drafts · 11 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>recipi<wbr>ents</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>cc</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>bcc</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>subject</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>body</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>atta<wbr>chments</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>status</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>updated</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>include_<wbr>signa<wbr>ture</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"> · 1</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>folders · 7 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>path</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>separa<wbr>tor</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>display_<wbr>name</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"> · &#x27;&#x27;</td></tr>
<tr><td align="left" valign="top" width="25%"><code>is_<wbr>local</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"> · 0</td></tr>
<tr><td align="left" valign="top" width="25%"><code>hidden</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"> · 0</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts · 4 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>subject</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>sender</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>recipi<wbr>ents</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>body</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_config · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>k</code></td><td align="left" valign="top" width="25%">SQLite dynamic · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>v</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_data · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>block</code></td><td align="left" valign="top" width="25%">BLOB</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_docsize · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>sz</code></td><td align="left" valign="top" width="25%">BLOB</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_idx · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>segid</code></td><td align="left" valign="top" width="25%">SQLite dynamic · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>term</code></td><td align="left" valign="top" width="25%">SQLite dynamic · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>pgno</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_rules · 6 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>kind</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>needle</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>folder_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>enabled</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"> · 1</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_locations · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>message_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>folder_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>previous_<wbr>folder_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_marks · 4 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>message_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>favorite</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"> · 0</td></tr>
<tr><td align="left" valign="top" width="25%"><code>tags</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"> · &#x27;&#x27;</td></tr>
<tr><td align="left" valign="top" width="25%"><code>color</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"> · &#x27;&#x27;</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_states · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>message_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>is_<wbr>read</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>messages · 12 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>folder_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>source_<wbr>key</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>sender</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>recipi<wbr>ents</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>subject</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>date</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>body</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>raw_<wbr>path</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>atta<wbr>chments</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>has_<wbr>atta<wbr>chments</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>sender_settings · 9 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>account_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>display_<wbr>name</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>from_<wbr>address</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>smtp_<wbr>host</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>smtp_<wbr>port</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>smtp_<wbr>security</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>smtp_<wbr>login</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>smtp_<wbr>secret</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>signa<wbr>ture</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>source_files · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>folder_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>source_<wbr>key</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>raw_<wbr>path</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
## Файл отдельного ящика

14 таблиц SQLite: 9 обычных, 1 виртуальная FTS5 и 4 внутренних таблицы FTS5. [Полная пустая схема](schema/mailbox.sql).

<table width="100%"><thead><tr><th width="250" align="left">Таблица</th><th width="250" align="left">Столбцов</th><th width="500" align="left">Назна<wbr>чение</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>accounts</code></td><td align="right" valign="top" width="25%">8</td><td align="left" valign="top" width="50%">Настро<wbr>йки подклю<wbr>чения и учётные данные в общей базе</td></tr>
<tr><td align="left" valign="top" width="25%"><code>folders</code></td><td align="right" valign="top" width="25%">7</td><td align="left" valign="top" width="50%">Папки сервера и лока<wbr>льные папки; display_<wbr>name не меняет серве<wbr>рный путь</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_<wbr>fts</code></td><td align="right" valign="top" width="25%">4</td><td align="left" valign="top" width="50%">Виртуа<wbr>льный полно<wbr>тексто<wbr>вый индекс писем</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_<wbr>fts_<wbr>config</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Внутре<wbr>нняя таблица индекса FTS5; обслу<wbr>живается SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_<wbr>fts_<wbr>data</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Внутре<wbr>нняя таблица индекса FTS5; обслу<wbr>живается SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_<wbr>fts_<wbr>docsize</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Внутре<wbr>нняя таблица индекса FTS5; обслу<wbr>живается SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mail_<wbr>fts_<wbr>idx</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">Внутре<wbr>нняя таблица индекса FTS5; обслу<wbr>живается SQLite</td></tr>
<tr><td align="left" valign="top" width="25%"><code>message_<wbr>locati<wbr>ons</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">Текущее лока<wbr>льное разме<wbr>щение; исходная папка сообще<wbr>ния сохра<wbr>няется</td></tr>
<tr><td align="left" valign="top" width="25%"><code>message_<wbr>marks</code></td><td align="right" valign="top" width="25%">4</td><td align="left" valign="top" width="50%">Избра<wbr>нное, теги и цвет</td></tr>
<tr><td align="left" valign="top" width="25%"><code>message_<wbr>states</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Лока<wbr>льный статус прочте<wbr>ния</td></tr>
<tr><td align="left" valign="top" width="25%"><code>messages</code></td><td align="right" valign="top" width="25%">12</td><td align="left" valign="top" width="50%">Поиско<wbr>вый каталог и путь исхо<wbr>дного письма</td></tr>
<tr><td align="left" valign="top" width="25%"><code>mirror_<wbr>meta</code></td><td align="right" valign="top" width="25%">2</td><td align="left" valign="top" width="50%">Версия и актуа<wbr>льность файла отде<wbr>льного ящика</td></tr>
<tr><td align="left" valign="top" width="25%"><code>origi<wbr>nals</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">MIME/<wbr>MSG-<wbr>ориги<wbr>налы в BLOB без пароля подклю<wbr>чения</td></tr>
<tr><td align="left" valign="top" width="25%"><code>source_<wbr>files</code></td><td align="right" valign="top" width="25%">3</td><td align="left" valign="top" width="50%">Соотве<wbr>тствие исхо<wbr>дного MSG/<wbr>MIME ключу импорта</td></tr>
</tbody></table>
<details>
<summary><strong>accounts · 8 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>name</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>protocol</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>host</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>port</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>security</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>login</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>secret</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>folders · 7 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>path</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>separa<wbr>tor</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>display_<wbr>name</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>is_<wbr>local</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"> · 0</td></tr>
<tr><td align="left" valign="top" width="25%"><code>hidden</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"> · 0</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts · 4 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>subject</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>sender</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>recipi<wbr>ents</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>body</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_config · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>k</code></td><td align="left" valign="top" width="25%">SQLite dynamic · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>v</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_data · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>block</code></td><td align="left" valign="top" width="25%">BLOB</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_docsize · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>sz</code></td><td align="left" valign="top" width="25%">BLOB</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mail_fts_idx · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>segid</code></td><td align="left" valign="top" width="25%">SQLite dynamic · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>term</code></td><td align="left" valign="top" width="25%">SQLite dynamic · NOT NULL</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>pgno</code></td><td align="left" valign="top" width="25%">SQLite dynamic</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_locations · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>message_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>folder_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>previous_<wbr>folder_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_marks · 4 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>message_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>favorite</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"> · 0</td></tr>
<tr><td align="left" valign="top" width="25%"><code>tags</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"> · &#x27;&#x27;</td></tr>
<tr><td align="left" valign="top" width="25%"><code>color</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"> · &#x27;&#x27;</td></tr>
</tbody></table>

</details>
<details>
<summary><strong>message_states · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>message_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>is_<wbr>read</code></td><td align="left" valign="top" width="25%">INTEGER · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>messages · 12 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>account_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>folder_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>source_<wbr>key</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>sender</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>recipi<wbr>ents</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>subject</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>date</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>body</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>raw_<wbr>path</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>atta<wbr>chments</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>has_<wbr>atta<wbr>chments</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>mirror_meta · 2 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>key</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>value</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>originals · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>path</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%">PK</td></tr>
<tr><td align="left" valign="top" width="25%"><code>sha256</code></td><td align="left" valign="top" width="25%">TEXT · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>content</code></td><td align="left" valign="top" width="25%">BLOB · NOT NULL</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>
<details>
<summary><strong>source_files · 3 столбцов</strong></summary>

<table width="100%"><thead><tr><th width="250" align="left">Столбец</th><th width="250" align="left">Тип / обяза<wbr>тельно<wbr>сть</th><th width="500" align="left">Ключ / значение по умолча<wbr>нию</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%"><code>folder_<wbr>id</code></td><td align="left" valign="top" width="25%">INTEGER</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>source_<wbr>key</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
<tr><td align="left" valign="top" width="25%"><code>raw_<wbr>path</code></td><td align="left" valign="top" width="25%">TEXT</td><td align="left" valign="top" width="50%"></td></tr>
</tbody></table>

</details>

## Связи и оригиналы

В общей базе внешние ключи объявлены для принадлежности папок и сообщений, состояний, меток, правил, контактов и настроек отправителя. `previous_folder_id` — логическая ссылка без FK; сопоставление `raw_path` и файла `objects/<hash>.*` также выполняется приложением. В зеркалах FK не объявлены: состав копируется и проверяется кодом `MailboxFiles`.

`mail_fts.rowid` логически соответствует `messages.id`; триггеры обновляют полнотекстовый индекс. Четыре shadow-таблицы FTS5 не являются отдельными пользовательскими модулями. [Все столбцы и физические FK в JSON](DATABASE_SCHEMA.json).

## Файлы вне базы

- `objects/` — MIME EML и сохранённые MSG с именем SHA-256; вложения остаются внутри оригинала.
- `staging/` — рабочие файлы импорта, включая копию PST; прерванная операция может оставить временные файлы.
- `view.json` — режим просмотра и выбранный ящик; `operations.log` — диагностический журнал.
- `Данные/Резервные копии/<дата-время-идентификатор>/Архив/` — база и оригиналы всего архива перед очисткой IMAP. Рядом сохраняются план и журнал операции. Копии могут содержать старые форматы паролей. Автоматического срока хранения нет.

Полная переносимая копия включает всю папку `Данные/Архив` при закрытой программе. Ни SQL-экспорт схемы, ни одна `archive.sqlite` без `objects` не являются полной копией почты. Порядок восстановления: [OPERATIONS.md](OPERATIONS.md).
