# Карта окон и состояний

[Индекс](INDEX.md) · [Каталог 19 снимков](SCREENSHOTS.md) · [Функции](USER_GUIDE.md)

Все рабочие окна принадлежат локальному пользователю Windows. Веб-ролей и отдельного административного кабинета нет. Основное окно и 13 групп диалогов перечислены по точкам создания форм, а не по числу файлов. Повторные состояния одного окна не объявляются отдельными кабинетами.

<table width="100%"><thead><tr><th width="250" align="left">Окно / группа</th><th width="250" align="left">Функции и состояния</th><th width="500" align="left">Реализация</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%">Главное окно</td><td align="left" valign="top" width="25%">Дерево, входя&shy;щие, фильтры, список, HTML/текст, дей&shy;ствия</td><td align="left" valign="top" width="50%">MainForm.cs · ClientMain.cs</td></tr>
<tr><td align="left" valign="top" width="25%">Ящик</td><td align="left" valign="top" width="25%">Добав&shy;ление и редак&shy;тиро&shy;вание полу&shy;чения; ошибка адреса или порта</td><td align="left" valign="top" width="50%">Dialogs.cs</td></tr>
<tr><td align="left" valign="top" width="25%">Импорт</td><td align="left" valign="top" width="25%">Выбор ящика и EML/MBOX/MSG/PST; без ящиков кнопки недо&shy;ступны</td><td align="left" valign="top" width="50%">Dialogs.cs</td></tr>
<tr><td align="left" valign="top" width="25%">Папка</td><td align="left" valign="top" width="25%">Выбор назна&shy;чения, созда&shy;ние локаль&shy;ной папки</td><td align="left" valign="top" width="50%">FolderDialog.cs</td></tr>
<tr><td align="left" valign="top" width="25%">Тексто&shy;вое имя</td><td align="left" valign="top" width="25%">Назва&shy;ние папки, тег или фильтр; правила пустого значе&shy;ния зависят от назна&shy;чения</td><td align="left" valign="top" width="50%">NameDialog.cs</td></tr>
<tr><td align="left" valign="top" width="25%">SMTP</td><td align="left" valign="top" width="25%">Отпра&shy;витель, TLS, подпись, отдель&shy;ный SMTP-пароль</td><td align="left" valign="top" width="50%">ClientDialogs.cs</td></tr>
<tr><td align="left" valign="top" width="25%">Кон&shy;такты</td><td align="left" valign="top" width="25%">Общий и отдель&shy;ный спра&shy;вочник, добавление / правка / удаление</td><td align="left" valign="top" width="50%">ClientDialogs.cs</td></tr>
<tr><td align="left" valign="top" width="25%">Контакт</td><td align="left" valign="top" width="25%">Имя, email и приме&shy;чание; про&shy;верка дубли&shy;ката</td><td align="left" valign="top" width="50%">ClientDialogs.cs</td></tr>
<tr><td align="left" valign="top" width="25%">Правила</td><td align="left" valign="top" width="25%">Список, вклю&shy;чение, созда&shy;ние, удале&shy;ние, приме&shy;нение</td><td align="left" valign="top" width="50%">ClientDialogs.cs</td></tr>
<tr><td align="left" valign="top" width="25%">Правило</td><td align="left" valign="top" width="25%">Условие, папка теку&shy;щего ящика, приме&shy;нение к старым письмам</td><td align="left" valign="top" width="50%">ClientDialogs.cs</td></tr>
<tr><td align="left" valign="top" width="25%">Письмо</td><td align="left" valign="top" width="25%">Новая запись, ответ, пере&shy;сылка, черно&shy;вик, ошибка адре&shy;сата, неиз&shy;вестный резуль&shy;тат</td><td align="left" valign="top" width="50%">ComposeForm.cs</td></tr>
<tr><td align="left" valign="top" width="25%">Анали&shy;тика</td><td align="left" valign="top" width="25%">Пустой / запол&shy;ненный период, месяцы, квар&shy;талы, годы, CSV</td><td align="left" valign="top" width="50%">AnalyticsForm.cs</td></tr>
<tr><td align="left" valign="top" width="25%">Без&shy;опас&shy;ность</td><td align="left" valign="top" width="25%">Пере&shy;носимый формат и защита паролей Windows</td><td align="left" valign="top" width="50%">CredentialPolicy.cs</td></tr>
<tr><td align="left" valign="top" width="25%">Черно&shy;вики и резуль&shy;таты</td><td align="left" valign="top" width="25%">Список draft/sending/failed/unknown, повтор&shy;ное откры&shy;тие редак&shy;тора</td><td align="left" valign="top" width="50%">ClientMain.cs · ShowDrafts</td></tr>
</tbody></table>

## Состояния и границы покрытия

Снимки 2.3.0 показывают пустые формы, заполненный список входящих, компактное и узкое окно, встроенные и внешние HTML-картинки, аналитику и редактор отправки. Это тестовые состояния с вымышленными данными.

Ошибочные адресаты, прерывание SMTP и неизвестный результат, отказ подтверждения удаления, отмена фоновой операции, действия на последней странице и обновление прочтения проверяются функциональными тестами. Отдельных снимков этих кратковременных сообщений и списка незавершённых отправок в текущем наборе нет. Они остаются в карте состояний и не заменяются рисованными изображениями.

Подключение к конкретному провайдеру, IMAP-ограничения, миграция пользовательской базы и импорт конкретного PST требуют отдельного проверочного сценария на копии. Скриншот не доказывает их успешность. Системная тёмная тема нативного WinForms-интерфейса не реализована; документация проверяется в обеих темах GitHub. Узкое окно программы — настольный интерфейс, а не выпуск для телефона.
