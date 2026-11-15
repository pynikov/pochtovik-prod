namespace MailArchive;

public class ArchiveDialogs
{
    public virtual string? Save(IWin32Window owner,string type,string filename)
    {
        using var dialog=new SaveFileDialog{Title=AppBrand.Title(type=="eml"?"Сохранение письма EML":type=="msg"?"Сохранение исходного MSG":"Сохранение вложения"),FileName=filename,Filter=type=="eml"?"Письмо EML|*.eml":type=="msg"?"Outlook MSG|*.msg":"Все файлы|*.*"};
        return dialog.ShowDialog(owner)==DialogResult.OK?dialog.FileName:null;
    }
    public virtual string[]? ImportFiles(IWin32Window owner,bool pst)
    {
        using var dialog=new OpenFileDialog{Title=AppBrand.Title(pst?"Импорт Outlook PST":"Импорт писем из файлов"),Multiselect=!pst,Filter=pst?"Outlook PST|*.pst":"Почтовые файлы|*.eml;*.mbox;*.mbx;*.msg|Все файлы (Thunderbird без расширения)|*.*"};
        return dialog.ShowDialog(owner)==DialogResult.OK?dialog.FileNames:null;
    }
    public virtual string? ImportFolder(IWin32Window owner)
    {
        using var dialog=new FolderBrowserDialog{Description=AppBrand.Title("Импорт писем из папки"),UseDescriptionForTitle=true};return dialog.ShowDialog(owner)==DialogResult.OK?dialog.SelectedPath:null;
    }
    public virtual void CopyText(string text)=>Clipboard.SetText(text);
    public virtual void Message(IWin32Window owner,string message)=>MessageBox.Show(owner,message,"Почтовый архив",MessageBoxButtons.OK,MessageBoxIcon.Information);
    public virtual string? Rename(IWin32Window owner,string caption,string name)
    {using var dialog=new NameDialog(caption,name);return dialog.ShowDialog(owner)==DialogResult.OK?dialog.Value:null;}
    public virtual bool ConfirmDelete(IWin32Window owner,string message)=>MessageBox.Show(owner,message,AppBrand.Title("Удаление из локального архива"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
    public virtual bool ConfirmServerCleanup(IWin32Window owner,string account)=>MessageBox.Show(owner,$"Скачать письма ящика «{account}», проверить резервную копию и удалить сохранённые письма с сервера?\n\nВ программе письма останутся. На сервере удаление необратимо.",AppBrand.Title("Очистка почтового сервера"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
    public virtual bool ConfirmAllServerCleanup(IWin32Window owner,string[] accounts,string[] excluded)=>MessageBox.Show(owner,"Скачать и очистить все IMAP-ящики?\n\n"+string.Join("\n",accounts.Select(a=>"• "+a))+"\n\nДля каждого ящика: скачать все папки, проверить резервную копию, затем удалить сохранённые письма с сервера. При ошибке загрузки ящик не очищается; обработка остальных продолжается.\n\nПисьма останутся в программе. На сервере удаление необратимо. Новые письма, поступившие после скачивания, могут остаться до следующего запуска."+(excluded.Length>0?"\n\nНе обрабатываются (не IMAP): "+string.Join(", ",excluded):""),AppBrand.Title("Скачивание и очистка всех ящиков"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
    public virtual long? ChooseFolder(IWin32Window owner,ArchiveStore store,long account){using var dialog=new FolderDialog(store,account);return dialog.ShowDialog(owner)==DialogResult.OK?dialog.FolderId:null;}
}
