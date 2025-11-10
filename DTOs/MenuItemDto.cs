namespace DTOs
{
    public class MenuItemDto
    {
        public int Id { get; set; }
        public string? Route { get; set; }
        public string Description { get; set; } = default!;
        public string? Icon { get; set; }
        public int? ParentId { get; set; }
    }
}
