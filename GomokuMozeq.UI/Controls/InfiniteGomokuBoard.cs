using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia.Interactivity;
using Avalonia.Media;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.UI.Controls;

public class InfiniteGomokuBoard : UserControl
{
    public static readonly RoutedEvent<CellClickedEventArgs> CellClickedEvent =
        RoutedEvent.Register<InfiniteGomokuBoard, CellClickedEventArgs>(nameof(CellClicked), RoutingStrategies.Bubble);

    public event EventHandler<CellClickedEventArgs> CellClicked
    {
        add => AddHandler(CellClickedEvent, value);
        remove => RemoveHandler(CellClickedEvent, value);
    }

    private void UpdateCursor(Point pos)
    {
        if (Board is null)
        {
            _hoverCell = null;
            Cursor = ArrowCursor;
            InvalidateVisual();
            return;
        }

        var bp = PixelToBoardPoint(pos);
        _hoverCell = Board.IsFree(bp) ? bp : null;

        Cursor = _hoverCell is null ? ArrowCursor : HandCursor;
        InvalidateVisual();
    }

    // Dependency Properties for DataBinding
    public static readonly StyledProperty<BoardState?> BoardProperty =
        AvaloniaProperty.Register<InfiniteGomokuBoard, BoardState?>(nameof(Board));

    public static readonly StyledProperty<BoardPoint?> LastAiMoveProperty =
        AvaloniaProperty.Register<InfiniteGomokuBoard, BoardPoint?>(nameof(LastAiMove));

    public static readonly StyledProperty<bool> ShowCoordinatesProperty =
        AvaloniaProperty.Register<InfiniteGomokuBoard, bool>(nameof(ShowCoordinates));

    // Properties to be bound from the ViewModel
    public BoardState? Board
    {
        get => GetValue(BoardProperty);
        set => SetValue(BoardProperty, value);
    }

    public BoardPoint? LastAiMove
    {
        get => GetValue(LastAiMoveProperty);
        set => SetValue(LastAiMoveProperty, value);
    }

    public bool ShowCoordinates
    {
        get => GetValue(ShowCoordinatesProperty);
        set => SetValue(ShowCoordinatesProperty, value);
    }

    // Internal state for viewport management
    private BoardPoint _viewportCenter = new(0, 0);
    private const double CellSize = 60.0;
    private readonly Pen _gridPen = new(new SolidColorBrush(Color.Parse("#555555")), 1);
    private readonly Pen _winPen = new(new SolidColorBrush(Colors.Black), 6, lineCap: PenLineCap.Round);
    private readonly SolidColorBrush _lastMoveBrush = new(Color.Parse("#80FFD700")); // 50 % opaque gold
    private readonly SolidColorBrush _offscreenIndicatorBrush = new(Colors.OrangeRed, 0.7);
    private readonly SolidColorBrush _hoverBrush = new(Color.Parse("#40000000")); // 25 % darken

    private BoardPoint? _hoverCell;

    private static readonly Cursor HandCursor = new(StandardCursorType.Hand);
    private static readonly Cursor ArrowCursor = new(StandardCursorType.Arrow);

    static InfiniteGomokuBoard()
    {
        AffectsRender<InfiniteGomokuBoard>(BoardProperty, LastAiMoveProperty, ShowCoordinatesProperty);
        FocusableProperty.OverrideDefaultValue<InfiniteGomokuBoard>(true);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();

        var pos = e.GetPosition(this);
        var clickedPoint = PixelToBoardPoint(pos);

        RaiseEvent(new CellClickedEventArgs(CellClickedEvent, clickedPoint));
        UpdateCursor(pos);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        UpdateCursor(e.GetPosition(this));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var moved = true;
        switch (e.Key)
        {
            case Key.Up: _viewportCenter = _viewportCenter with { Y = _viewportCenter.Y + 1 }; break;
            case Key.Down: _viewportCenter = _viewportCenter with { Y = _viewportCenter.Y - 1 }; break;
            case Key.Left: _viewportCenter = _viewportCenter with { X = _viewportCenter.X - 1 }; break;
            case Key.Right: _viewportCenter = _viewportCenter with { X = _viewportCenter.X + 1 }; break;
            default: moved = false; break;
        }

        if (moved)
        {
            InvalidateVisual(); // Trigger a redraw
            e.Handled = true;
        }
    }

    public override void Render(DrawingContext context)
    {
        if (Board is null) return;
        Focus();

        var (cols, rows) = GetVisibleCellCounts();
        var topLeft = GetTopLeft(cols, rows);

        for (var y = 0; y <= rows; y++)
        {
            for (var x = 0; x <= cols; x++)
            {
                var cellRect = new Rect(x * CellSize, y * CellSize, CellSize, CellSize);
                var boardPoint = new BoardPoint(topLeft.X + x, topLeft.Y - y);

                // Highlight last AI move
                if (LastAiMove.HasValue && LastAiMove.Value == boardPoint)
                {
                    context.FillRectangle(_lastMoveBrush, cellRect);
                }

                // Hover highlight 
                if (_hoverCell.HasValue && _hoverCell.Value == boardPoint)
                {
                    context.FillRectangle(_hoverBrush, cellRect);
                }

                DrawPiece(context, Board[boardPoint], cellRect);

                if (ShowCoordinates)
                {
                    DrawCoordinates(context, boardPoint, cellRect);
                }
            }
        }

        // Grid lines
        for (var i = 0; i <= cols; i++)
        {
            context.DrawLine(_gridPen, new Point(i * CellSize, 0), new Point(i * CellSize, Bounds.Height));
        }

        for (var i = 0; i <= rows; i++)
        {
            context.DrawLine(_gridPen, new Point(0, i * CellSize), new Point(Bounds.Width, i * CellSize));
        }

        // Winning strike
        if (Board.GetWinner(out var winCells) is not Player.None)
        {
            DrawWinningStrike(context, winCells, topLeft);
        }

        DrawOffscreenIndicator(context, topLeft, cols, rows);
    }

    private (int cols, int rows) GetVisibleCellCounts()
    {
        var cols = (int)Math.Ceiling(Bounds.Width / CellSize);
        var rows = (int)Math.Ceiling(Bounds.Height / CellSize);
        return (cols, rows);
    }

    private BoardPoint GetTopLeft(int cols, int rows) =>
        new(_viewportCenter.X - cols / 2, _viewportCenter.Y + rows / 2);

    private BoardPoint PixelToBoardPoint(Point pos)
    {
        var (cols, rows) = GetVisibleCellCounts();
        var topLeft = GetTopLeft(cols, rows);

        return new BoardPoint(
            topLeft.X + (int)(pos.X / CellSize),
            topLeft.Y - (int)(pos.Y / CellSize));
    }

    private static void DrawPiece(DrawingContext context, Player player, Rect rect)
    {
        if (player == Player.None) return;

        var pen = new Pen(player == Player.X ? Brushes.Red : Brushes.Blue, 3);
        const double padding = CellSize * 0.2;

        if (player == Player.X)
        {
            context.DrawLine(pen, new Point(rect.Left + padding, rect.Top + padding),
                new Point(rect.Right - padding, rect.Bottom - padding));
            context.DrawLine(pen, new Point(rect.Right - padding, rect.Top + padding),
                new Point(rect.Left + padding, rect.Bottom - padding));
        }
        else // Player.O
        {
            context.DrawEllipse(null, pen, rect.Center, (CellSize / 2.0) - padding, (CellSize / 2.0) - padding);
        }
    }

    private void DrawWinningStrike(DrawingContext ctx, IReadOnlyCollection<BoardPoint> winCells, BoardPoint topLeft)
    {
        if (winCells.Count == 0) return;

        // `winCells` is collinear, therefore taking min / max gives the two ends.
        var start = winCells.MinBy(p => (p.X, p.Y));
        var end = winCells.MaxBy(p => (p.X, p.Y));

        ctx.DrawLine(_winPen, BoardPointToPixelCenter(start, topLeft), BoardPointToPixelCenter(end, topLeft));
    }

    private static void DrawCoordinates(DrawingContext context, BoardPoint point, Rect rect)
    {
        var formattedText = new FormattedText(
            $"{point.X},{point.Y}",
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            new Typeface("Arial"),
            10,
            Brushes.DimGray
        );

        var textPosition = new Point(rect.Right - formattedText.Width - 2, rect.Top + 2);
        context.DrawText(formattedText, textPosition);
    }

    private void DrawOffscreenIndicator(DrawingContext context, BoardPoint topLeft, int cols, int rows)
    {
        if (!LastAiMove.HasValue) return;

        var move = LastAiMove.Value;
        const double thickness = 5.0;

        // Highlight borders
        if (move.X < topLeft.X)
            context.FillRectangle(_offscreenIndicatorBrush, new Rect(0, 0, thickness, Bounds.Height));
        if (move.X > topLeft.X + cols - 1)
            context.FillRectangle(_offscreenIndicatorBrush,
                new Rect(Bounds.Width - thickness, 0, thickness, Bounds.Height));
        if (move.Y > topLeft.Y)
            context.FillRectangle(_offscreenIndicatorBrush, new Rect(0, 0, Bounds.Width, thickness));
        if (move.Y < topLeft.Y - rows + 1)
            context.FillRectangle(_offscreenIndicatorBrush,
                new Rect(0, Bounds.Height - thickness, Bounds.Width, thickness));
    }

    private static Point BoardPointToPixelCenter(BoardPoint bp, BoardPoint topLeft)
    {
        double col = bp.X - topLeft.X;
        double row = topLeft.Y - bp.Y;

        return new Point((col + 0.5) * CellSize, (row + 0.5) * CellSize);
    }
}

public class CellClickedEventArgs(RoutedEvent routedEvent, BoardPoint point) : RoutedEventArgs(routedEvent)
{
    public BoardPoint Point { get; } = point;
}