using System.Windows;
using System.Windows.Controls;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static void WeighOrders(Round round, Grid table)
    {
        int columns = round.Marks == 0 ? 3 : 4;
        if (table.Children.Count == 0)
        {
            string[] labels = ["订单", "个数", "重量（克）", "全麦"];
            foreach (int width in new[] {48, 42, 80, 42}.Take(columns))
                table.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width) });
            for (int r = 0; r < 3; r++)
            {
                table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                for (int c = 0; c < columns; c++)
                {
                    var cell = Text(r == 0 ? labels[c] : "", r == 0 ? 12 : 14, "Hint", r != 0);
                    cell.HorizontalAlignment = c == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Center;
                    Grid.SetRow(cell, r);
                    Grid.SetColumn(cell, c);
                    table.Children.Add(cell);
                }
            }
        }
        for (int r = 1; r <= 2; r++)
        {
            bool active = r == (round.Sealed == 0 ? 1 : 2);
            var line = round.OrderLine(r);
            for (int c = 0; c < columns; c++)
            {
                var cell = (TextBlock)table.Children[r * columns + c];
                cell.Text = line[c];
                cell.SetResourceReference(TextBlock.ForegroundProperty, active ? "Mint" : "Hint");
            }
        }
        Name(table, round.Status, "bread.orders");
    }
}
