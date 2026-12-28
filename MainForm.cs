using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

public class MainForm : Form
{
    private const string ForumOrigin = "https://forum.arizona-swag.com";
    private const int MaxItemsPerFeed = 200;

    private class Feed
    {
        public string Key;
        public string SectionName;
        public string ForumUrl;
        public ListView ListView;
        public List<FrmThread> Items = new List<FrmThread>();
        public HashSet<string> SeenIds = new HashSet<string>();
    }

    private class NotifItem
    {
        public string Section;
        public string Title;
        public string Author;
        public string TimeText;
        public string Url;
    }

    private readonly SettingsData settings;
    private readonly List<Feed> feeds = new List<Feed>();
    private readonly JavaScriptSerializer json = new JavaScriptSerializer();
    private readonly List<NotificationForm> activeNotifs = new List<NotificationForm>();
    private readonly bool notifyTest;

    private WebView2 forumWv;
    private Panel hostPanel;
    private WinterHeader header;
    private WinterBoard board;
    private Label lblInterval;
    private NumericUpDown numForum;
    private Button btnCheck;
    private Button btnTest;
    private Button btnOpenForum;
    private Label lblStatus;
    private Font boldFont;
    private Font regularFont;
    private Font placeholderFont;
    private Timer forumTimer;
    private Timer testTimer;
    private NotifyIcon trayIcon;
    private ContextMenuStrip trayMenu;
    private Icon appIcon;

    private bool wvOk;
    private bool forumPollRunning;
    private bool forumBaselineDone;
    private bool closing;
    private DateTime lastForumNav = DateTime.MinValue;
    private DateTime lastForumOk = DateTime.MinValue;
    private string forumStatusText = "Форум: инициализация...";
    private int totalNew;

    public MainForm()
    {
        settings = SettingsStore.Load();
        notifyTest = Environment.GetCommandLineArgs().Any(a => string.Equals(a, "--notify-test", StringComparison.OrdinalIgnoreCase));

        this.Text = "Arizona Swag — новые жалобы";
        this.ClientSize = new Size(1220, 780);
        this.MinimumSize = new Size(1020, 640);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = WinterArt.Navy;
        this.Font = new Font("Segoe UI", 9F);
        this.AutoScaleMode = AutoScaleMode.Dpi;
        this.appIcon = WinterArt.CreateIcon();
        this.Icon = appIcon;

        boldFont = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        regularFont = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        placeholderFont = new Font("Segoe UI", 9.5F, FontStyle.Italic);

        BuildUi();
        SetupTrayIcon();
        BuildTimers();
        UpdateStatusBar();

        this.Shown += OnShownHandler;
        this.FormClosing += OnFormClosingHandler;
    }

    private static Label MakeHeaderLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Font = new Font("Segoe UI", 8.8F, FontStyle.Bold),
            ForeColor = WinterArt.IceText,
            BackColor = Color.Transparent
        };
    }

    private static ListView MakeListView()
    {
        return new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            HideSelection = false,
            MultiSelect = false,
            GridLines = true,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(30, 41, 59),
            Font = new Font("Segoe UI", 9.75F, FontStyle.Bold)
        };
    }

    private Button MakeFlatButton(string text, Color back, Color fore, Color border, Color hover)
    {
        var b = new Button
        {
            Text = text,
            Size = new Size(112, 28),
            FlatStyle = FlatStyle.Flat,
            BackColor = back,
            ForeColor = fore,
            Cursor = Cursors.Hand,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };
        b.FlatAppearance.BorderSize = border.IsEmpty ? 0 : 1;
        if (!border.IsEmpty)
        {
            b.FlatAppearance.BorderColor = border;
        }
        b.FlatAppearance.MouseOverBackColor = hover;
        return b;
    }

    private void BuildUi()
    {
        hostPanel = new Panel
        {
            Location = new Point(0, 0),
            Size = new Size(8, 8),
            BackColor = Color.Transparent
        };
        forumWv = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.White };
        hostPanel.Controls.Add(forumWv);

        header = new WinterHeader { Dock = DockStyle.Top };

        lblInterval = MakeHeaderLabel("Интервал, с");
        numForum = new NumericUpDown
        {
            Size = new Size(48, 25),
            Minimum = 5,
            Maximum = 60,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            BorderStyle = BorderStyle.FixedSingle
        };
        btnCheck = MakeFlatButton("Проверить сейчас", Color.FromArgb(255, 209, 102), Color.FromArgb(10, 30, 58),
            Color.Empty, Color.FromArgb(255, 224, 140));
        btnCheck.Size = new Size(134, 28);
        btnCheck.FlatAppearance.MouseDownBackColor = Color.FromArgb(240, 190, 80);
        btnCheck.Click += (s, e) => OnCheckNow();

        btnTest = MakeFlatButton("Тест уведомления", Color.FromArgb(30, 78, 121), Color.White,
            Color.FromArgb(74, 124, 172), Color.FromArgb(44, 98, 146));
        btnTest.Size = new Size(136, 28);
        btnTest.Click += (s, e) => ShowTestNotification();

        btnOpenForum = MakeFlatButton("Открыть форум", Color.FromArgb(185, 40, 48), Color.White,
            Color.Empty, Color.FromArgb(212, 60, 68));
        btnOpenForum.Size = new Size(112, 28);
        btnOpenForum.FlatAppearance.MouseDownBackColor = Color.FromArgb(160, 30, 38);
        btnOpenForum.Click += (s, e) => OpenUrl(ForumOrigin + "/forums/11/");

        header.Controls.Add(lblInterval);
        header.Controls.Add(numForum);
        header.Controls.Add(btnCheck);
        header.Controls.Add(btnTest);
        header.Controls.Add(btnOpenForum);
        header.Resize += (s, e) => LayoutHeaderControls();

        board = new WinterBoard { Dock = DockStyle.Fill };
        board.CardLeft.Title = "Жалобы на администрацию";
        board.CardRight.Title = "Жалобы на игроков";

        var lvAdmin = MakeListView();
        lvAdmin.Columns.Add("Тема", 420);
        lvAdmin.Columns.Add("Автор", 130);
        lvAdmin.Columns.Add("Время создания", 140);
        lvAdmin.Font = regularFont;
        lvAdmin.Resize += (s, e) => FitTitleColumn(lvAdmin);

        var lvPlayers = MakeListView();
        lvPlayers.Columns.Add("Тема", 420);
        lvPlayers.Columns.Add("Автор", 130);
        lvPlayers.Columns.Add("Время создания", 140);
        lvPlayers.Font = regularFont;
        lvPlayers.Resize += (s, e) => FitTitleColumn(lvPlayers);

        board.CardLeft.ListView = lvAdmin;
        board.CardRight.ListView = lvPlayers;
        board.Controls.Add(lvAdmin);
        board.Controls.Add(lvPlayers);

        var statusBar = new Panel { Dock = DockStyle.Bottom, Height = 30, BackColor = Color.FromArgb(7, 21, 41) };
        lblStatus = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 8, 0),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = WinterArt.IceText,
            AutoEllipsis = true,
            BackColor = Color.Transparent
        };
        statusBar.Controls.Add(lblStatus);

        this.Controls.Add(board);
        this.Controls.Add(statusBar);
        this.Controls.Add(header);
        this.Controls.Add(hostPanel);
        hostPanel.BringToFront();
        hostPanel.Location = new Point(this.ClientSize.Width - 10, 0);
        hostPanel.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        feeds.Add(new Feed
        {
            Key = "11",
            SectionName = "Жалобы на администрацию",
            ForumUrl = ForumOrigin + "/forums/11/",
            ListView = lvAdmin
        });
        feeds.Add(new Feed
        {
            Key = "9",
            SectionName = "Жалобы на игроков",
            ForumUrl = ForumOrigin + "/forums/9/",
            ListView = lvPlayers
        });

        foreach (var f in feeds)
        {
            var feed = f;
            feed.ListView.MouseDoubleClick += (s, e) =>
            {
                var hit = feed.ListView.HitTest(e.Location);
                if (hit.Item != null)
                {
                    var t = hit.Item.Tag as FrmThread;
                    if (t != null)
                    {
                        OpenUrl(t.Url);
                    }
                }
            };
        }

        numForum.Value = Math.Max(5, Math.Min(60, settings.ForumIntervalSec));
        LayoutHeaderControls();
        board.Relayout();
        RefreshFeedView(feeds[0]);
        RefreshFeedView(feeds[1]);
    }

    private void LayoutHeaderControls()
    {
        if (header == null || btnOpenForum == null)
        {
            return;
        }
        int right = header.ClientSize.Width - 14;
        btnOpenForum.Location = new Point(right - btnOpenForum.Width, 64);
        right -= btnOpenForum.Width + 8;
        btnTest.Location = new Point(right - btnTest.Width, 64);
        right -= btnTest.Width + 8;
        btnCheck.Location = new Point(right - btnCheck.Width, 64);
        right -= btnCheck.Width + 10;
        numForum.Location = new Point(right - numForum.Width, 65);
        right -= numForum.Width + 10;
        lblInterval.Location = new Point(Math.Max(20, right - lblInterval.Width), 69);
    }

    private void FitTitleColumn(ListView lv)
    {
        int fixedWidth = lv.Columns[1].Width + lv.Columns[2].Width;
        int w = lv.ClientSize.Width - fixedWidth - 4;
        if (w < 150) w = 150;
        lv.Columns[0].Width = w;
    }

    private void SetupTrayIcon()
    {
        trayMenu = new ContextMenuStrip();
        trayMenu.Items.Add("Показать окно", null, (s, e) => RestoreFromTray());
        trayMenu.Items.Add("Тест уведомления", null, (s, e) => ShowTestNotification());
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("Выход", null, (s, e) => Close());

        trayIcon = new NotifyIcon
        {
            Icon = appIcon,
            Text = "Arizona Swag — новые жалобы",
            ContextMenuStrip = trayMenu,
            Visible = true
        };
        trayIcon.DoubleClick += (s, e) => RestoreFromTray();
    }

    private void RestoreFromTray()
    {
        Show();
        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }
        Activate();
    }

    private void BuildTimers()
    {
        forumTimer = new Timer { Interval = settings.ForumIntervalSec * 1000 };
        forumTimer.Tick += async (s, e) => await PollForumsNow();

        testTimer = new Timer { Interval = 8000 };
        testTimer.Tick += (s, e) =>
        {
            testTimer.Stop();
            if (notifyTest && !closing)
            {
                InjectTestThreads();
            }
        };

        numForum.ValueChanged += (s, e) =>
        {
            settings.ForumIntervalSec = (int)numForum.Value;
            if (forumTimer != null)
            {
                forumTimer.Interval = settings.ForumIntervalSec * 1000;
            }
            SettingsStore.Save(settings);
        };
    }

    private async void OnShownHandler(object sender, EventArgs e)
    {
        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }
        BeginInvoke((Action)(() =>
        {
            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }
            Show();
            Activate();
        }));
        await InitWebViewAsync();
    }

    private void OnFormClosingHandler(object sender, FormClosingEventArgs e)
    {
        closing = true;
        try
        {
            forumTimer.Stop();
            testTimer.Stop();
            foreach (var nf in activeNotifs.ToArray())
            {
                try
                {
                    nf.Close();
                }
                catch
                {
                }
            }
            trayIcon.Visible = false;
            trayIcon.Dispose();
        }
        catch
        {
        }
    }

    private async Task InitWebViewAsync()
    {
        try
        {
            AppPaths.Ensure();
            AppPaths.ExtractLoader();
            CoreWebView2Environment.SetLoaderDllFolderPath(AppPaths.LoaderDir);
            var env = await CoreWebView2Environment.CreateAsync(null, AppPaths.UserDataFolder);
            await forumWv.EnsureCoreWebView2Async(env);

            var s = forumWv.CoreWebView2.Settings;
            s.AreDefaultContextMenusEnabled = false;
            s.AreDevToolsEnabled = false;
            s.IsStatusBarEnabled = false;
            s.AreBrowserAcceleratorKeysEnabled = false;
            s.IsZoomControlEnabled = false;
            s.IsPasswordAutosaveEnabled = false;
            s.IsGeneralAutofillEnabled = false;

            Diag.Log("init ok, UA=" + forumWv.CoreWebView2.Settings.UserAgent);
            wvOk = true;
            StartForumLoad();
            forumTimer.Start();
            var ignorePoll = PollForumsNow();
            if (notifyTest)
            {
                testTimer.Start();
            }
        }
        catch (Exception ex)
        {
            wvOk = false;
            forumStatusText = "Форум: WebView2 недоступен";
            UpdateStatusBar();
            Diag.Log("init failed: " + ex);
            MessageBox.Show(this,
                "Не удалось запустить встроенный браузер WebView2.\n\n" +
                "Установите Microsoft Edge WebView2 Runtime (бесплатно, с сайта Microsoft) и перезапустите приложение.\n\n" +
                "Техническая ошибка: " + ex.Message,
                "Arizona Swag Monitor", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void StartForumLoad()
    {
        lastForumNav = DateTime.Now;
        forumStatusText = "Форум: загрузка страницы...";
        UpdateStatusBar();
        try
        {
            if (wvOk)
            {
                string target = ForumOrigin + "/forums/11/?order=post_date&direction=desc";
                Diag.Log("StartForumLoad -> " + target);
                forumWv.CoreWebView2.Navigate(target);
            }
        }
        catch (Exception ex)
        {
            Diag.Log("StartForumLoad ex " + ex.Message);
        }
    }

    private async Task PollForumsNow()
    {
        if (!wvOk || forumPollRunning || closing)
        {
            return;
        }
        forumPollRunning = true;
        try
        {
            await forumWv.ExecuteScriptAsync(Scripts.ForumKick(11));
            await forumWv.ExecuteScriptAsync(Scripts.ForumKick(9));
            string json11 = null;
            string json9 = null;
            for (int i = 0; i < 60 && (json11 == null || json9 == null); i++)
            {
                await Task.Delay(150);
                if (closing)
                {
                    return;
                }
                if (json11 == null)
                {
                    json11 = NonEmpty(Unquote(await forumWv.ExecuteScriptAsync(Scripts.ForumRead(11))));
                }
                if (json9 == null)
                {
                    json9 = NonEmpty(Unquote(await forumWv.ExecuteScriptAsync(Scripts.ForumRead(9))));
                }
            }
            if (json11 == null || json9 == null)
            {
                Diag.Log("poll timeout");
                forumStatusText = "Форум: страница не ответила, повторю запрос...";
                UpdateStatusBar();
                return;
            }
            var res11 = json.Deserialize<ForumResult>(json11);
            var res9 = json.Deserialize<ForumResult>(json9);
            bool challenge = (res11 != null && res11.Challenge) || (res9 != null && res9.Challenge);
            if (challenge)
            {
                await Task.Delay(3000);
                if (closing)
                {
                    return;
                }
                OnForumChallenge();
                return;
            }

            bool baseline = !forumBaselineDone;
            var freshAdmin = ApplyForumResult(feeds[0], res11, baseline);
            var freshPlayers = ApplyForumResult(feeds[1], res9, baseline);

            if (freshAdmin == null && freshPlayers == null)
            {
                string err = (res11 != null && !res11.Ok ? res11.Error : null) ?? (res9 != null && !res9.Ok ? res9.Error : null);
                forumStatusText = "Форум: ошибка запроса" + (string.IsNullOrEmpty(err) ? "" : " — " + err);
                UpdateStatusBar();
                return;
            }

            if (baseline)
            {
                if (freshAdmin != null && freshPlayers != null)
                {
                    forumBaselineDone = true;
                    Diag.Log("baseline captured: " + feeds[0].SeenIds.Count + "/" + feeds[1].SeenIds.Count);
                }
                lastForumOk = DateTime.Now;
                forumStatusText = "Форум: на связи, жду новые темы · обновлено " + lastForumOk.ToString("HH:mm:ss");
                UpdateStatusBar();
                return;
            }

            lastForumOk = DateTime.Now;
            if (!forumBaselineDone)
            {
                forumStatusText = "Форум: ожидание полной загрузки разделов...";
                UpdateStatusBar();
                return;
            }

            int addedNow = 0;
            if (freshAdmin != null && freshAdmin.Count > 0)
            {
                addedNow += freshAdmin.Count;
                OnNewThreadsFound(feeds[0], freshAdmin);
            }
            if (freshPlayers != null && freshPlayers.Count > 0)
            {
                addedNow += freshPlayers.Count;
                OnNewThreadsFound(feeds[1], freshPlayers);
            }
            totalNew += addedNow;
            forumStatusText = "Форум: обновлено " + lastForumOk.ToString("HH:mm:ss") + " · новых тем за сессию: " + totalNew;
            UpdateStatusBar();
        }
        catch (Exception ex)
        {
            if (!closing)
            {
                Diag.Log("poll ex " + ex);
                forumStatusText = "Форум: ошибка — " + ex.Message;
                UpdateStatusBar();
            }
        }
        finally
        {
            forumPollRunning = false;
        }
    }

    private void OnForumChallenge()
    {
        Diag.Log("challenge state, sinceNav=" + (DateTime.Now - lastForumNav).TotalSeconds.ToString("0.0"));
        forumStatusText = "Форум: проверка браузера...";
        UpdateStatusBar();
        if (DateTime.Now - lastForumNav > TimeSpan.FromSeconds(15))
        {
            StartForumLoad();
        }
    }

    private List<FrmThread> ApplyForumResult(Feed feed, ForumResult res, bool baseline)
    {
        if (res == null)
        {
            Diag.Log("forum " + feed.Key + ": empty response");
            return null;
        }
        if (!res.Ok)
        {
            if (!res.Challenge)
            {
                Diag.Log("forum " + feed.Key + ": " + res.Error);
            }
            return null;
        }
        var items = (res.Items ?? new FrmThread[0])
            .Where(i => i != null && !i.Sticky && !string.IsNullOrEmpty(i.Id))
            .OrderByDescending(i => i.Timestamp)
            .ToList();
        var fresh = new List<FrmThread>();
        foreach (var it in items)
        {
            if (string.IsNullOrEmpty(it.Url))
            {
                it.Url = ForumOrigin + "/threads/" + it.Id + "/";
            }
            if (feed.SeenIds.Contains(it.Id))
            {
                continue;
            }
            feed.SeenIds.Add(it.Id);
            if (baseline)
            {
                continue;
            }
            it.IsNew = true;
            fresh.Add(it);
        }
        return fresh;
    }

    private void OnNewThreadsFound(Feed feed, List<FrmThread> fresh)
    {
        foreach (var old in feed.Items)
        {
            old.IsNew = false;
        }
        feed.Items.InsertRange(0, fresh);
        if (feed.Items.Count > MaxItemsPerFeed)
        {
            feed.Items.RemoveRange(MaxItemsPerFeed, feed.Items.Count - MaxItemsPerFeed);
        }
        RefreshFeedView(feed);

        int shown = 0;
        foreach (var t in fresh)
        {
            if (shown >= 3)
            {
                break;
            }
            shown++;
            ShowNotification(new NotifItem
            {
                Section = feed.SectionName,
                Title = t.Title,
                Author = t.Author,
                TimeText = t.TimeText,
                Url = t.Url
            });
        }
    }

    private void RefreshFeedView(Feed feed)
    {
        var lv = feed.ListView;
        lv.BeginUpdate();
        try
        {
            lv.Items.Clear();
            if (feed.Items.Count == 0)
            {
                var empty = new ListViewItem(new[] { "Пока новых тем нет — жду появления...", "", "" });
                empty.ForeColor = Color.FromArgb(107, 114, 128);
                empty.Font = placeholderFont;
                lv.Items.Add(empty);
            }
            else
            {
                foreach (var t in feed.Items)
                {
                    var item = new ListViewItem(new[] { t.Title, t.Author, t.TimeText });
                    item.Tag = t;
                    if (t.IsNew)
                    {
                        item.Font = boldFont;
                        item.BackColor = Color.FromArgb(255, 242, 204);
                        item.ForeColor = Color.FromArgb(120, 53, 15);
                    }
                    else
                    {
                        item.Font = regularFont;
                    }
                    lv.Items.Add(item);
                }
            }
        }
        finally
        {
            lv.EndUpdate();
        }
        if (board != null)
        {
            if (board.CardLeft.ListView == feed.ListView)
            {
                board.CardLeft.Count = feed.Items.Count;
            }
            else
            {
                board.CardRight.Count = feed.Items.Count;
            }
            board.Invalidate();
        }
    }

    private Point NotificationTarget(int index)
    {
        var wa = Screen.PrimaryScreen.WorkingArea;
        int x = wa.Right - NotificationForm.CardWidth - 16;
        int y = wa.Bottom - NotificationForm.CardHeight - 16 - index * (NotificationForm.CardHeight + 10);
        if (y < wa.Top + 8)
        {
            y = wa.Top + 8;
        }
        return new Point(x, y);
    }

    private void ShowNotification(NotifItem n)
    {
        if (closing)
        {
            return;
        }
        while (activeNotifs.Count >= 4)
        {
            var oldest = activeNotifs[0];
            activeNotifs.RemoveAt(0);
            try
            {
                oldest.Close();
            }
            catch
            {
            }
        }
        var notif = new NotificationForm(n.Section, n.Title, n.Author, n.TimeText, n.Url);
        notif.FormClosed += (s, e) =>
        {
            activeNotifs.Remove(notif);
            RearrangeNotifications();
        };
        activeNotifs.Add(notif);
        notif.ShowAt(NotificationTarget(activeNotifs.Count - 1));
    }

    private void RearrangeNotifications()
    {
        for (int i = 0; i < activeNotifs.Count; i++)
        {
            activeNotifs[i].SetTarget(NotificationTarget(i), true);
        }
    }

    private void ShowTestNotification()
    {
        ShowNotification(new NotifItem
        {
            Section = "Жалобы на администрацию",
            Title = "Тестовая жалоба: проверка уведомления",
            Author = "Проверка",
            TimeText = DateTime.Now.ToString("dd.MM.yyyy HH:mm"),
            Url = ForumOrigin + "/forums/11/"
        });
    }

    private void InjectTestThreads()
    {
        long now = GetUnixTimestamp(DateTime.Now);
        string timeText = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
        OnNewThreadsFound(feeds[0], new List<FrmThread>
        {
            new FrmThread
            {
                Id = "test-adm-" + now,
                Url = ForumOrigin + "/forums/11/",
                Title = "Тестовая жалоба на администратора (проверка уведомления)",
                Author = "Проверка",
                TimeText = timeText,
                Timestamp = now,
                IsNew = true
            }
        });
        OnNewThreadsFound(feeds[1], new List<FrmThread>
        {
            new FrmThread
            {
                Id = "test-plr-" + now,
                Url = ForumOrigin + "/forums/9/",
                Title = "Тестовая жалоба на игрока (проверка уведомления)",
                Author = "Проверка",
                TimeText = timeText,
                Timestamp = now - 1,
                IsNew = true
            }
        });
        totalNew += 2;
        forumStatusText = "Форум: обновлено " + lastForumOk.ToString("HH:mm:ss") + " · новых тем за сессию: " + totalNew;
        UpdateStatusBar();
    }

    private static long GetUnixTimestamp(DateTime local)
    {
        return (long)(local.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
    }

    private void OnCheckNow()
    {
        if (!wvOk)
        {
            return;
        }
        if (DateTime.Now - lastForumNav > TimeSpan.FromSeconds(10) && (DateTime.Now - lastForumOk > TimeSpan.FromSeconds(30)))
        {
            StartForumLoad();
        }
        var ignore = PollForumsNow();
    }

    private void OpenUrl(string url)
    {
        try
        {
            if (!string.IsNullOrEmpty(url))
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
        }
        catch
        {
        }
    }

    private string Unquote(string raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return "";
        }
        if (raw[0] == '"')
        {
            try
            {
                return json.Deserialize<string>(raw) ?? "";
            }
            catch
            {
                return "";
            }
        }
        return raw;
    }

    private static string NonEmpty(string value)
    {
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private void UpdateStatusBar()
    {
        if (lblStatus == null)
        {
            return;
        }
        lblStatus.Text = forumStatusText;
    }
}
