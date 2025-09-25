using System.ComponentModel.DataAnnotations.Schema;

namespace RedMangoApi.Models
{
    public class CartItem
    {
        public int Id { get; set; }
        public int MenuItemId { get; set; } = new();
        [ForeignKey("MenuItemId")]
        public MenuItem MenuItem { get; set; }
        public int Quantity { get; set; }
        public int ShoppingCartId { get; set; }
    }
}
