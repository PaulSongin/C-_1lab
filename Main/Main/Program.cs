using System;
using System.IO;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

public class FoundColor
{
    public Color Color { get; }
    public string Word { get; }
    public string Sentence { get; }

    public FoundColor(Color color, string word, string sentence)
    {
        Color = color;
        Word = word;
        Sentence = sentence;
    }
}

public class PaletteForm : Form
{
    private readonly FoundColor[] foundColors;
    private const int SquareSize = 50;
    private const int MaxPerRow = 15;
    private readonly RichTextBox infoBox;
    private readonly Button exitButton;

    public PaletteForm(FoundColor[] colors)
    {
        foundColors = colors ?? Array.Empty<FoundColor>();

        Width = MaxPerRow * SquareSize + 80;
        Height = (int)Math.Ceiling((double)foundColors.Length / MaxPerRow) * SquareSize + 280;
        Text = "Палитра книги";
        DoubleBuffered = true;

        infoBox = new RichTextBox
        {
            Location = new Point(10, Height - 210),
            Width = Width - 40,
            Height = 160,
            Font = new Font("Arial", 11),
            ReadOnly = true
        };
        Controls.Add(infoBox);

        exitButton = new Button
        {
            Text = "Выход",
            Location = new Point(10, Height - 40),
            Size = new Size(100, 30)
        };
        exitButton.Click += (s, e) => Close();
        Controls.Add(exitButton);

        Paint += PaletteForm_Paint;
        MouseClick += PaletteForm_MouseClick;
    }

    private void PaletteForm_Paint(object sender, PaintEventArgs e)
    {
        for (int i = 0; i < foundColors.Length; i++)
        {
            int x = (i % MaxPerRow) * SquareSize;
            int y = (i / MaxPerRow) * SquareSize;
            using (var brush = new SolidBrush(foundColors[i].Color))
                e.Graphics.FillRectangle(brush, x, y, SquareSize, SquareSize);
            e.Graphics.DrawRectangle(Pens.Black, x, y, SquareSize, SquareSize);
        }
    }

    private void PaletteForm_MouseClick(object sender, MouseEventArgs e)
    {
        int col = e.X / SquareSize;
        int row = e.Y / SquareSize;
        int index = row * MaxPerRow + col;

        if (index < 0 || index >= foundColors.Length) return;

        var item = foundColors[index];
        var color = item.Color;
        var word = item.Word;
        var sentence = item.Sentence;

        string colorName = color.IsKnownColor ? color.Name : $"#{color.R:X2}{color.G:X2}{color.B:X2}";

        infoBox.Clear();
        infoBox.SelectionFont = new Font("Arial", 11, FontStyle.Bold);
        infoBox.AppendText($"Цвет: {colorName}\n\n");

        infoBox.SelectionFont = new Font("Arial", 11, FontStyle.Regular);
        infoBox.AppendText("Предложение: ");

        int start = infoBox.TextLength;
        infoBox.AppendText(sentence.Trim());

        string sentNorm = sentence.ToLowerInvariant().Replace('ё', 'е');
        string wordNorm = word.ToLowerInvariant().Replace('ё', 'е');
        int pos = sentNorm.IndexOf(wordNorm, StringComparison.OrdinalIgnoreCase);
        if (pos >= 0)
        {
            infoBox.Select(start + pos, word.Length);
            infoBox.SelectionFont = new Font("Arial", 11, FontStyle.Bold);

            double luminance = (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B) / 255.0;
            infoBox.SelectionColor = luminance > 0.6 ? Color.Black : Color.White;
            infoBox.SelectionBackColor = color;

            infoBox.Select(infoBox.TextLength, 0);
        }
    }
}

class Program
{
    [STAThread]
    static void Main()
    {
        string text;
        try
        {
            text = File.ReadAllText("input.txt");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка чтения input.txt: {ex.Message}");
            return;
        }

        string[] sentences = Regex.Split(text, @"(?<=[.!?])\s+");

        var colorMap = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase)
        {
            {"красн", Color.Red},
            {"син", Color.Blue},
            {"зел", Color.Green},
            {"желт", Color.Yellow},
            {"черн", Color.Black},
            {"бел", Color.White},
            {"оранж", Color.Orange},
            {"фиолет", Color.Purple},
            {"розов", Color.Pink},
            {"серебр", Color.Silver},
            {"сер", Color.Gray},
            {"коричн", Color.Brown},
            {"голуб", Color.LightBlue},
            {"бирюз", Color.Turquoise},
            {"ультрамарин", Color.MediumBlue},
            {"небесн", Color.SkyBlue},
            {"ал", Color.Crimson},
            {"борд", Color.Maroon},
            {"изумруд", Color.DarkGreen},
            {"лайм", Color.Lime},
            {"золот", Color.Gold},
        };

        var ordered = colorMap.OrderByDescending(kv => kv.Key.Length).ToArray();
        var found = new List<FoundColor>();

        foreach (string sentence in sentences)
        {
            if (string.IsNullOrWhiteSpace(sentence)) continue;

            string normalizedSentence = sentence.ToLowerInvariant().Replace('ё', 'е');

            foreach (Match m in Regex.Matches(normalizedSentence, @"\p{L}+"))
            {
                string wordNorm = m.Value;
                string originalWord;
                try
                {
                    originalWord = sentence.Substring(m.Index, m.Length);
                }
                catch
                {
                    originalWord = m.Value;
                }

                foreach (var kv in ordered)
                {
                    string key = kv.Key.ToLowerInvariant();

                    if (wordNorm == key || Regex.IsMatch(wordNorm, $"^{Regex.Escape(key)}[а-я]*$"))
                    {
                        found.Add(new FoundColor(kv.Value, originalWord, sentence.Trim()));
                        break;
                    }
                }
            }
        }

        if (found.Count == 0)
        {
            MessageBox.Show("Цвета не найдены в тексте!");
            return;
        }

        Application.EnableVisualStyles();
        Application.Run(new PaletteForm(found.ToArray()));
    }
}
