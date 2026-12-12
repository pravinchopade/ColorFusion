namespace ColorFusion.Core
{
    /// <summary>
    /// Pure data model representing a single color tile on the board.
    /// </summary>
    public class TileModel
    {
        public int Id { get; }
        public ColorType Color { get; set; }
        public GridPosition Position { get; set; }

        public TileModel(int id, ColorType color, GridPosition position)
        {
            Id = id;
            Color = color;
            Position = position;
        }

        public TileModel Clone()
        {
            return new TileModel(Id, Color, Position);
        }
    }
}
