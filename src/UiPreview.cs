namespace MailArchive;

internal static class UiPreview
{
    [STAThread]
    public static void Run(string root,string destination)
    {
        ApplicationConfiguration.Initialize();Directory.CreateDirectory(destination);using var store=new ArchiveStore(root);using var form=new MainForm(store){Opacity=0,ShowInTaskbar=false};
        form.Shown+=async(_,_)=>
        {
            try
            {
                await Task.Delay(1200);
                for(int cycle=0;cycle<8;cycle++)
                {
                    form.WindowState=FormWindowState.Minimized;await Task.Delay(20);
                    form.WindowState=FormWindowState.Normal;
                    foreach(var width in new[]{660,1000,1400,1920,660})
                    {
                        form.PreviewLayout(width,650,cycle%2==0,cycle%3==0);await Task.Delay(20);
                    }
                    form.WindowState=FormWindowState.Maximized;await Task.Delay(20);form.WindowState=FormWindowState.Normal;
                }
                foreach(var (name,w,h,compact,open) in new[]{("preview",1400,850,false,false),("compact",1400,850,true,false),("laptop",1000,720,false,false),("small",660,600,false,false),("small-reader",660,600,false,true),("wide",1920,1000,false,false)})
                {
                    form.PreviewLayout(w,h,compact,open);await Task.Delay(150);using var bitmap=new Bitmap(form.Width,form.Height);form.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));bitmap.Save(Path.Combine(destination,name+".png"));
                }
                using(var account=new AccountDialog(){Opacity=0,ShowInTaskbar=false}){account.Show(form);await Task.Delay(100);using var bitmap=new Bitmap(account.Width,account.Height);account.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));bitmap.Save(Path.Combine(destination,"account.png"));account.Close();}
                using(var import=new ImportDialog(store.Accounts(),null){Opacity=0,ShowInTaskbar=false}){import.Show(form);await Task.Delay(100);using var bitmap=new Bitmap(import.Width,import.Height);import.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));bitmap.Save(Path.Combine(destination,"import.png"));import.Close();}
                ButtonChecks(destination);
                form.PreviewLayout(1400,850,false);form.CheckTreePainting(destination);
                await form.CheckModeMenu();
                await UiFunctionalTests.Run(destination,form);
                await BulkActionTests.Run(Path.Combine(destination,"bulk-actions"));
                await ReadStateTests.Run(Path.Combine(destination,"read-state"),form);
                File.WriteAllText(Path.Combine(destination,"result.txt"),"PASS: UI layouts and dialogs rendered successfully\r\nPASS: Button hover/press/leave repaint restores original pixels\r\nPASS: Button invocation, Space, Enter/default action, accessibility and disabled behavior\r\nPASS: Mailbox tree hover/leave and selection repaint restores original pixels\r\nPASS: Mode menu opens, selects and closes 20 times without disposed-object errors");
            }
            catch(Exception ex){File.WriteAllText(Path.Combine(destination,"result.txt"),ex.ToString());Environment.ExitCode=1;}
            finally{form.Close();}
        };
        Application.Run(form);
    }
    static void ButtonChecks(string destination)
    {
        using var window=new Form{ClientSize=new(600,220),BackColor=Palette.Canvas,Opacity=0,ShowInTaskbar=false};
        var buttons=new List<ButtonProbe>();
        foreach(var (text,x,over,down) in new[]{("Обычная",22,false,false),("Наведение",212,true,false),("Нажатие",402,true,true)})
        {
            var secondary=new ButtonProbe{Text=text,Location=new(x,40),Width=170};var primary=new ButtonProbe{Text=text,Location=new(x,100),Width=170,Primary=true};window.Controls.Add(secondary);window.Controls.Add(primary);buttons.Add(secondary);buttons.Add(primary);secondary.PreviewInteraction(over,down);primary.PreviewInteraction(over,down);
        }
        window.Show();var button=buttons[0];int clicks=0;button.Click+=(_,_)=>clicks++;
        byte[] Pixels(){using var bmp=new Bitmap(button.Width,button.Height);button.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));using var bytes=new MemoryStream();bmp.Save(bytes,System.Drawing.Imaging.ImageFormat.Png);return bytes.ToArray();}
        button.PreviewInteraction(false,false);var before=Pixels();for(int i=0;i<20;i++){button.PreviewInteraction(true,false);Pixels();button.PreviewInteraction(true,true);Pixels();button.PreviewInteraction(false,false);}
        if(!before.SequenceEqual(Pixels()))throw new Exception("Button painting leaves artifacts after hover/press.");
        button.PerformClick();button.SpaceClick();button.EnterClick();window.AcceptButton=button;window.AcceptButton.PerformClick();button.AccessibilityObject.DoDefaultAction();if(clicks!=5)throw new Exception("Keyboard/default/accessibility click failed.");
        button.Enabled=false;button.PerformClick();if(clicks!=5)throw new Exception("Disabled button accepts clicks.");button.Enabled=true;button.PreviewInteraction(false,false);
        using var bitmap=new Bitmap(window.Width,window.Height);window.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(destination,"button-states.png"));window.Close();
    }
    sealed class ButtonProbe:RoundedButton
    {
        public void SpaceClick(){OnKeyDown(new KeyEventArgs(Keys.Space));OnKeyUp(new KeyEventArgs(Keys.Space));}
        public void EnterClick()=>ProcessDialogKey(Keys.Enter);
    }
}
