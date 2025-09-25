using System.ComponentModel.DataAnnotations;

namespace RedMangoApi.Models.DTO
{
    public class UpdateMenuItemDTO
    {
        public int id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string SpecialTag { get; set; }
        public string Category { get; set; }
        [Range(0, int.MaxValue)]
        public double Price { get; set; }
        public string Image { get; set; }
        public IFormFile File { get; set; }
    }
}
