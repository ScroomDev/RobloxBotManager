using RBX_Alt_Manager.Api;
using RBX_Alt_Manager.Classes;
using RBX_Alt_Manager.Forms;
using RBX_Alt_Manager.Models;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace RBX_Alt_Manager
{
    public partial class AccountManager
    {
        private Panel modernNavigation;
        private Panel modernHeader;
        private Panel modernContent;
        private Panel dashboardPage;
        private Panel queuePage;
        private ModernCard accountsCard;
        private ModernCard launchCard;
        private ModernCard queueCard;
        private ListView queueListView;
        private Label pageTitleLabel;
        private Label pageSubtitleLabel;
        private ModernNavButton dashboardNavButton;
        private ModernNavButton queueNavButton;

        private void InitializeModernLayout(StatusStrip statusStrip)
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9F);
            MinimumSize = new Size(980, 620);
            Size = new Size(1120, 680);

            modernNavigation = new Panel { Dock = DockStyle.Left, Width = 176, Padding = new Padding(12) };
            modernHeader = new Panel { Dock = DockStyle.Top, Height = 72, Padding = new Padding(24, 13, 18, 8) };
            modernContent = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18) };
            statusStrip.Dock = DockStyle.Bottom;
            statusStrip.Height = 28;

            Controls.Add(modernContent);
            Controls.Add(modernHeader);
            Controls.Add(modernNavigation);
            Controls.Add(statusStrip);

            BuildNavigation();
            BuildHeader();
            BuildDashboard();
            BuildQueuePage();
            ShowModernPage(dashboardPage, dashboardNavButton, "Account workspace", "Launch and manage your Roblox account fleet");
            ApplyModernTheme();

            PasswordPanel.BringToFront();
            ResumeLayout(true);
        }

        private void BuildNavigation()
        {
            Label brand = new Label { Text = "RAM", Font = new Font("Segoe UI Semibold", 20F), AutoSize = true, Location = new Point(20, 20) };
            Label version = new Label { Text = FoundationVersion.Current, Font = new Font("Segoe UI", 8F), AutoSize = true, Location = new Point(22, 54) };
            modernNavigation.Controls.Add(brand);
            modernNavigation.Controls.Add(version);

            FlowLayoutPanel navigationItems = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Location = new Point(12, 100),
                Width = 152,
                Height = 330
            };
            dashboardNavButton = CreateNavButton("Accounts", (sender, args) => ShowModernPage(dashboardPage, dashboardNavButton, "Account workspace", "Launch and manage your Roblox account fleet"));
            queueNavButton = CreateNavButton("Launch queue", (sender, args) => ShowModernPage(queuePage, queueNavButton, "Launch queue", "Live state, retries, and managed instances"));
            navigationItems.Controls.Add(dashboardNavButton);
            navigationItems.Controls.Add(queueNavButton);
            navigationItems.Controls.Add(CreateNavButton("Account control", (sender, args) => LaunchNexus.PerformClick()));
            navigationItems.Controls.Add(CreateNavButton("Settings", (sender, args) => ConfigButton.PerformClick()));
            navigationItems.Controls.Add(CreateNavButton("Theme", (sender, args) => EditTheme.PerformClick()));
            modernNavigation.Controls.Add(navigationItems);

            Button communityButton = new Button
            {
                Text = "Community",
                FlatStyle = FlatStyle.Flat,
                Height = 36,
                Width = 136,
                Location = new Point(20, 520),
                Cursor = Cursors.Hand
            };
            communityButton.Click += (sender, args) => JoinDiscord.PerformClick();
            modernNavigation.Controls.Add(communityButton);
            modernNavigation.Resize += (sender, args) => communityButton.Top = modernNavigation.ClientSize.Height - 58;

            EditTheme.Visible = false;
            LaunchNexus.Visible = false;
            JoinDiscord.Visible = false;
        }

        private ModernNavButton CreateNavButton(string text, EventHandler click)
        {
            ModernNavButton button = new ModernNavButton { Text = text, Width = 152, Margin = new Padding(0, 0, 0, 7) };
            button.Click += click;
            return button;
        }

        private void BuildHeader()
        {
            pageTitleLabel = new Label { Font = new Font("Segoe UI Semibold", 15F), AutoSize = true, Location = new Point(24, 10) };
            pageSubtitleLabel = new Label { Font = new Font("Segoe UI", 8.5F), AutoSize = true, Location = new Point(26, 41) };
            modernHeader.Controls.Add(pageTitleLabel);
            modernHeader.Controls.Add(pageSubtitleLabel);

            ConfigButton.Parent = modernHeader;
            DonateButton.Parent = modernHeader;
            ArgumentsB.Parent = modernHeader;
            ConfigButton.Anchor = DonateButton.Anchor = ArgumentsB.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            modernHeader.Resize += (sender, args) =>
            {
                DonateButton.Location = new Point(modernHeader.ClientSize.Width - 42, 22);
                ConfigButton.Location = new Point(modernHeader.ClientSize.Width - 76, 22);
                ArgumentsB.Location = new Point(modernHeader.ClientSize.Width - 110, 22);
            };
        }

        private void BuildDashboard()
        {
            dashboardPage = new Panel { Dock = DockStyle.Fill };
            TableLayoutPanel columns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66F));
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            dashboardPage.Controls.Add(columns);

            accountsCard = new ModernCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 9, 0) };
            launchCard = new ModernCard { Dock = DockStyle.Fill, Margin = new Padding(9, 0, 0, 0), AutoScroll = true };
            columns.Controls.Add(accountsCard, 0, 0);
            columns.Controls.Add(launchCard, 1, 0);
            modernContent.Controls.Add(dashboardPage);

            Panel accountsHeader = new Panel { Dock = DockStyle.Top, Height = 54 };
            accountsHeader.Controls.Add(SectionTitle("Accounts"));
            accountsHeader.Controls.Add(SectionHint("Select one or more accounts to launch"));
            accountsCard.Controls.Add(accountsHeader);

            Panel accountActions = new Panel { Dock = DockStyle.Bottom, Height = 58, Padding = new Padding(0, 12, 0, 0) };
            accountsCard.Controls.Add(accountActions);
            MoveToActionBar(Add, accountActions, 0, 112);
            MoveToActionBar(Remove, accountActions, 120, 92);
            MoveToActionBar(OpenBrowser, accountActions, 220, 138);
            HideUsernamesCheckbox.Parent = accountActions;
            HideUsernamesCheckbox.AutoSize = true;
            accountActions.Resize += (sender, args) => HideUsernamesCheckbox.Location = new Point(accountActions.ClientSize.Width - HideUsernamesCheckbox.Width, 21);

            AccountsView.Parent = accountsCard;
            AccountsView.Dock = DockStyle.Fill;
            AccountsView.BorderStyle = BorderStyle.None;
            AccountsView.SendToBack();
            accountsHeader.BringToFront();
            accountActions.BringToFront();

            DownloadProgressBar.Parent = accountsHeader;
            DownloadProgressBar.Visible = false;
            DLChromiumLabel.Parent = accountsHeader;
            DLChromiumLabel.Visible = false;

            BuildLaunchCard();
        }

        private void BuildLaunchCard()
        {
            launchCard.Controls.Add(SectionTitle("Quick launch"));
            CurrentPlace.Parent = launchCard;
            CurrentPlace.Font = new Font("Segoe UI", 8F);
            MoveLabel(LabelPlaceID, launchCard, "PLACE ID");
            MoveLabel(LabelJobID, launchCard, "SERVER / JOB ID");
            MoveLabel(LabelUserID, launchCard, "FOLLOW USER");

            Control[] controls = { PlaceID, JobID, UserID, Alias, DescriptionBox, HistoryIcon, ShuffleIcon, SaveToAccount, JoinServer, Follow, SetAlias, SetDescription, ServerList, BrowserButton };
            foreach (Control control in controls)
            {
                control.Parent = launchCard;
                control.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            }

            JoinServer.Text = "Launch selected accounts";
            Follow.Text = "Follow user";
            BrowserButton.Text = "Account utilities";
            ServerList.Text = "Server tools";
            StylePrimaryButton(JoinServer);
            foreach (Button button in new[] { Follow, SetAlias, SetDescription, ServerList, BrowserButton }) StyleSecondaryButton(button);
            launchCard.Resize += (sender, args) => LayoutLaunchCard();
            LayoutLaunchCard();
        }

        private void LayoutLaunchCard()
        {
            int width = Math.Max(220, launchCard.ClientSize.Width - 32);
            Label title = launchCard.Controls.OfType<Label>().FirstOrDefault(x => x.Text == "Quick launch");
            title?.SetBounds(16, 18, width, 28);
            CurrentPlace.SetBounds(18, 46, width - 36, 18);
            LabelPlaceID.SetBounds(18, 74, width, 16);
            PlaceID.SetBounds(18, 92, width - 58, 28);
            HistoryIcon.SetBounds(width - 30, 97, 18, 18);
            LabelJobID.SetBounds(18, 130, width, 16);
            JobID.SetBounds(18, 148, width - 58, 28);
            ShuffleIcon.SetBounds(width - 30, 154, 18, 18);
            SaveToAccount.SetBounds(width - 55, 151, 24, 24);
            JoinServer.SetBounds(18, 190, width - 18, 40);
            LabelUserID.SetBounds(18, 248, width, 16);
            UserID.SetBounds(18, 266, width - 18, 28);
            Follow.SetBounds(18, 304, width - 18, 36);
            Alias.SetBounds(18, 358, width - 110, 28);
            SetAlias.SetBounds(width - 82, 356, 82, 32);
            DescriptionBox.SetBounds(18, 402, width - 18, 64);
            SetDescription.SetBounds(18, 476, width - 18, 34);
            int half = (width - 26) / 2;
            ServerList.SetBounds(18, 524, half, 36);
            BrowserButton.SetBounds(26 + half, 524, half, 36);
        }

        private void BuildQueuePage()
        {
            queuePage = new Panel { Dock = DockStyle.Fill, Visible = false };
            modernContent.Controls.Add(queuePage);
            queueCard = new ModernCard { Dock = DockStyle.Fill };
            queuePage.Controls.Add(queueCard);

            Panel queueHeader = new Panel { Dock = DockStyle.Top, Height = 62 };
            queueHeader.Controls.Add(SectionTitle("Launch activity"));
            queueHeader.Controls.Add(SectionHint("FIFO execution with retries and live process state"));
            queueCard.Controls.Add(queueHeader);

            Panel queueActions = new Panel { Dock = DockStyle.Bottom, Height = 58, Padding = new Padding(0, 12, 0, 0) };
            Button cancel = new Button { Text = "Cancel all", Width = 110, Height = 34, Location = new Point(0, 12) };
            Button clear = new Button { Text = "Clear completed", Width = 130, Height = 34, Location = new Point(120, 12) };
            StyleSecondaryButton(cancel);
            StyleSecondaryButton(clear);
            cancel.Click += (sender, args) => CancelLaunching();
            clear.Click += (sender, args) => { launchQueueService.ClearCompleted(); RefreshQueueList(); };
            queueActions.Controls.Add(cancel);
            queueActions.Controls.Add(clear);
            queueCard.Controls.Add(queueActions);

            queueListView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                BorderStyle = BorderStyle.None,
                HeaderStyle = ColumnHeaderStyle.Nonclickable
            };
            queueListView.Columns.Add("Account", 220);
            queueListView.Columns.Add("State", 110);
            queueListView.Columns.Add("Attempt", 75);
            queueListView.Columns.Add("Place", 120);
            queueListView.Columns.Add("Message", 360);
            queueCard.Controls.Add(queueListView);
            queueListView.SendToBack();
            queueHeader.BringToFront();
            queueActions.BringToFront();
        }

        private void ShowModernPage(Control page, ModernNavButton activeButton, string title, string subtitle)
        {
            if (dashboardPage == null || queuePage == null) return;
            dashboardPage.Visible = ReferenceEquals(page, dashboardPage);
            queuePage.Visible = ReferenceEquals(page, queuePage);
            page.BringToFront();
            dashboardNavButton.Active = ReferenceEquals(activeButton, dashboardNavButton);
            queueNavButton.Active = ReferenceEquals(activeButton, queueNavButton);
            pageTitleLabel.Text = title;
            pageSubtitleLabel.Text = subtitle;
            ApplyModernTheme();
            if (queuePage.Visible) RefreshQueueList();
        }

        private void RefreshQueueList()
        {
            if (queueListView == null || queueListView.IsDisposed) return;
            if (queueListView.InvokeRequired)
            {
                queueListView.BeginInvoke(new Action(RefreshQueueList));
                return;
            }

            queueListView.BeginUpdate();
            queueListView.Items.Clear();
            foreach (LaunchRequest request in launchQueueService.Snapshot())
            {
                ListViewItem item = new ListViewItem(request.Username);
                item.SubItems.Add(request.State.ToString());
                item.SubItems.Add(request.Attempt.ToString());
                item.SubItems.Add(request.PlaceId.ToString());
                item.SubItems.Add(request.Message ?? string.Empty);
                queueListView.Items.Add(item);
            }
            queueListView.EndUpdate();
        }

        private void ApplyModernTheme()
        {
            if (modernNavigation == null) return;
            Color background = ThemeEditor.FormsBackground;
            Color surface = ThemeEditor.AccountBackground;
            Color subtle = background.DarkenOrBrighten(0.08f);
            Color accent = ThemeEditor.TextBoxesBorder;
            Color foreground = ThemeEditor.FormsForeground;

            modernNavigation.BackColor = subtle;
            modernHeader.BackColor = background;
            modernContent.BackColor = background;
            dashboardPage.BackColor = background;
            queuePage.BackColor = background;
            foreach (ModernCard card in new[] { accountsCard, launchCard, queueCard }.Where(x => x != null))
            {
                card.BackColor = surface;
                card.ForeColor = foreground;
                card.BorderColor = accent;
                card.Invalidate();
            }

            foreach (ModernNavButton button in modernNavigation.Controls.OfType<FlowLayoutPanel>().SelectMany(x => x.Controls.OfType<ModernNavButton>()))
            {
                button.FlatAppearance.BorderSize = 0;
                button.FlatAppearance.MouseOverBackColor = accent.DarkenOrBrighten(0.12f);
                button.BackColor = button.Active ? accent : Color.Transparent;
                button.ForeColor = button.Active ? ThemeEditor.TextBoxesForeground : foreground;
            }

            pageTitleLabel.ForeColor = foreground;
            pageSubtitleLabel.ForeColor = ThemeEditor.LabelForeground;
            if (queueListView != null)
            {
                queueListView.BackColor = surface;
                queueListView.ForeColor = ThemeEditor.AccountForeground;
            }
            StylePrimaryButton(JoinServer);
        }

        private static Label SectionTitle(string text) => new Label { Text = text, Font = new Font("Segoe UI Semibold", 12F), AutoSize = true, Location = new Point(0, 5) };
        private static Label SectionHint(string text) => new Label { Text = text, Font = new Font("Segoe UI", 8F), AutoSize = true, Location = new Point(2, 31) };

        private static void MoveToActionBar(Control control, Panel parent, int x, int width)
        {
            control.Parent = parent;
            control.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            control.SetBounds(x, 12, width, 34);
            if (control is Button button) StyleSecondaryButton(button);
        }

        private static void MoveLabel(Label label, Control parent, string text)
        {
            label.Parent = parent;
            label.Text = text;
            label.Font = new Font("Segoe UI Semibold", 7.5F);
            label.AutoSize = false;
        }

        private static void StylePrimaryButton(Button button)
        {
            if (button == null) return;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = ThemeEditor.TextBoxesBorder;
            button.ForeColor = ThemeEditor.TextBoxesForeground;
            button.Cursor = Cursors.Hand;
            button.Font = new Font("Segoe UI Semibold", 9F);
        }

        private static void StyleSecondaryButton(Button button)
        {
            if (button == null) return;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = ThemeEditor.ButtonsBorder;
            button.BackColor = ThemeEditor.ButtonsBackground;
            button.ForeColor = ThemeEditor.ButtonsForeground;
            button.Cursor = Cursors.Hand;
        }
    }
}
