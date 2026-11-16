# Карта окон и состояний

[Индекс](INDEX.md) · [Каталог 19 снимков](SCREENSHOTS.md) · [Функции](USER_GUIDE.md)

Все рабочие окна принадлежат локальному пользователю Windows. Веб-ролей и отдельного административного кабинета нет. Основное окно и 13 групп диалогов перечислены по точкам создания форм, а не по числу файлов. Повторные состояния одного окна не объявляются отдельными кабинетами.

<table width="100%"><thead><tr><th width="250" align="left">Окно / группа</th><th width="250" align="left">Функции и состоя<wbr>ния</th><th width="500" align="left">Реали<wbr>зация</th></tr></thead><tbody>
<tr><td align="left" valign="top" width="25%">Главное окно</td><td align="left" valign="top" width="25%">Дерево, входящие, фильтры, список, HTML/<wbr>текст, действия</td><td align="left" valign="top" width="50%">Main<wbr>Form.<wbr>cs · Client<wbr>Main.<wbr>cs</td></tr>
<tr><td align="left" valign="top" width="25%">Ящик</td><td align="left" valign="top" width="25%">Доба<wbr>вление и реда<wbr>ктиро<wbr>вание получе<wbr>ния; ошибка адреса или порта</td><td align="left" valign="top" width="50%">Dialogs.<wbr>cs</td></tr>
<tr><td align="left" valign="top" width="25%">Импорт</td><td align="left" valign="top" width="25%">Выбор ящика и EML/<wbr>MBOX/<wbr>MSG/<wbr>PST; без ящиков кнопки недо<wbr>ступны</td><td align="left" valign="top" width="50%">Dialogs.<wbr>cs</td></tr>
<tr><td align="left" valign="top" width="25%">Папка</td><td align="left" valign="top" width="25%">Выбор назна<wbr>чения, создание лока<wbr>льной папки</td><td align="left" valign="top" width="50%">Folder<wbr>Dialog.<wbr>cs</td></tr>
<tr><td align="left" valign="top" width="25%">Тексто<wbr>вое имя</td><td align="left" valign="top" width="25%">Название папки, тег или фильтр; правила пустого значения зависят от назна<wbr>чения</td><td align="left" valign="top" width="50%">Name<wbr>Dialog.<wbr>cs</td></tr>
<tr><td align="left" valign="top" width="25%">SMTP</td><td align="left" valign="top" width="25%">Отпра<wbr>витель, TLS, подпись, отде<wbr>льный SMTP-<wbr>пароль</td><td align="left" valign="top" width="50%">Client<wbr>Dialogs.<wbr>cs</td></tr>
<tr><td align="left" valign="top" width="25%">Контакты</td><td align="left" valign="top" width="25%">Общий и отде<wbr>льный справо<wbr>чник, доба<wbr>вление/<wbr>правка/<wbr>удаление</td><td align="left" valign="top" width="50%">Client<wbr>Dialogs.<wbr>cs</td></tr>
<tr><td align="left" valign="top" width="25%">Контакт</td><td align="left" valign="top" width="25%">Имя, email и приме<wbr>чание; проверка дубли<wbr>ката</td><td align="left" valign="top" width="50%">Client<wbr>Dialogs.<wbr>cs</td></tr>
<tr><td align="left" valign="top" width="25%">Правила</td><td align="left" valign="top" width="25%">Список, включе<wbr>ние, создание, удаление, приме<wbr>нение</td><td align="left" valign="top" width="50%">Client<wbr>Dialogs.<wbr>cs</td></tr>
<tr><td align="left" valign="top" width="25%">Правило</td><td align="left" valign="top" width="25%">Условие, папка текущего ящика, приме<wbr>нение к старым письмам</td><td align="left" valign="top" width="50%">Client<wbr>Dialogs.<wbr>cs</td></tr>
<tr><td align="left" valign="top" width="25%">Письмо</td><td align="left" valign="top" width="25%">Новая запись, ответ, пересы<wbr>лка, черновик, ошибка адресата, неизве<wbr>стный резу<wbr>льтат</td><td align="left" valign="top" width="50%">Compose<wbr>Form.<wbr>cs</td></tr>
<tr><td align="left" valign="top" width="25%">Анали<wbr>тика</td><td align="left" valign="top" width="25%">Пустой / запо<wbr>лненный период, месяцы, кварталы, годы, CSV</td><td align="left" valign="top" width="50%">Analy<wbr>tics<wbr>Form.<wbr>cs</td></tr>
<tr><td align="left" valign="top" width="25%">Безопа<wbr>сность</td><td align="left" valign="top" width="25%">Перено<wbr>симый формат и защита паролей Windows</td><td align="left" valign="top" width="50%">Crede<wbr>ntial<wbr>Policy.<wbr>cs</td></tr>
<tr><td align="left" valign="top" width="25%">Черно<wbr>вики и резу<wbr>льтаты</td><td align="left" valign="top" width="25%">Список draft/<wbr>sending/<wbr>failed/<wbr>unknown, повто<wbr>рное открытие реда<wbr>ктора</td><td align="left" valign="top" width="50%">Client<wbr>Main.<wbr>cs · Show<wbr>Drafts</td></tr>
</tbody></table>

## Состояния и границы покрытия

Снимки 2.3.0 показывают пустые формы, заполненный список входящих, компактное и узкое окно, встроенные и внешние HTML-картинки, аналитику и редактор отправки. Это тестовые состояния с вымышленными данными.

Ошибочные адресаты, прерывание SMTP и неизвестный результат, отказ подтверждения удаления, отмена фоновой операции, действия на последней странице и обновление прочтения проверяются функциональными тестами. Отдельных снимков этих кратковременных сообщений и списка незавершённых отправок в текущем наборе нет. Они остаются в карте состояний и не заменяются рисованными изображениями.

Подключение к конкретному провайдеру, IMAP-ограничения, миграция пользовательской базы и импорт конкретного PST требуют отдельного проверочного сценария на копии. Скриншот не доказывает их успешность. Системная тёмная тема нативного WinForms-интерфейса не реализована; документация проверяется в обеих темах GitHub. Узкое окно программы — настольный интерфейс, а не выпуск для телефона.
