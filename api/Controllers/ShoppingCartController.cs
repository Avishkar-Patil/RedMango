using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedMangoApi.Data;
using RedMangoApi.Models;
using System.Net;

namespace RedMangoApi.Controllers
{
    [Route("api/ShoppingCart")]
    [ApiController]
    public class ShoppingCartController : ControllerBase
    {
        private readonly ApplicationResponse _response;
        private readonly ApplicationDbContext _context;

        public ShoppingCartController(ApplicationDbContext context) 
        {
            _context = context;
            _response = new();
        }

        [HttpGet]
        public async Task<ActionResult<ApplicationResponse>> GetShoppingCart(string userId)
        {
            try
            {
                if (string.IsNullOrEmpty(userId)) {
                    _response.StatusCode = HttpStatusCode.BadRequest;
                    _response.IsSuccess = false;
                    return BadRequest(_response);
                }

                ShoppingCart shoppingCartFromDb = await _context.ShoppingCarts.Include(u => u.CartItems).ThenInclude(u => u.MenuItem).FirstOrDefaultAsync(u => u.UserId == userId);

                if(shoppingCartFromDb != null && shoppingCartFromDb.CartItems.Count > 0)
                {
                    shoppingCartFromDb.CartTotal = shoppingCartFromDb.CartItems.Sum(u => u.Quantity * u.MenuItem.Price);
                }

                _response.StatusCode = HttpStatusCode.OK;
                _response.IsSuccess = true;
                _response.Result = shoppingCartFromDb;
                return Ok(_response);
            }
            catch (Exception ex)
            {
                _response.StatusCode = HttpStatusCode.InternalServerError;
                _response.IsSuccess = false;
                _response.Errors = new List<string>() { ex.Message};
            }

            return _response;
        }

        [HttpPost]
        public async Task<ActionResult<ApplicationResponse>> AddOrUpdateIteamInCart(string userId, int menuItemId, int updateByQuantity)
        {
            ShoppingCart shoppingCartFromDb = await _context.ShoppingCarts.Include(u => u.CartItems).FirstOrDefaultAsync(u => u.UserId == userId);
            MenuItem menueItemFromDb = await _context.MenuItems.FirstOrDefaultAsync(u => u.Id == menuItemId);

            if(menueItemFromDb == null)
            {
                _response.IsSuccess = false;
                _response.StatusCode = HttpStatusCode.BadRequest;
                return BadRequest(_response);
            }

            if (shoppingCartFromDb == null)
            {
                ShoppingCart shoppingCart = new() { 
                    UserId = userId,
                };

                await _context.ShoppingCarts.AddAsync(shoppingCart);
                await _context.SaveChangesAsync();

                CartItem cartItem = new()
                {
                    MenuItemId = menuItemId,
                    Quantity = updateByQuantity,
                    ShoppingCartId = shoppingCart.Id,
                    MenuItem = null
                };

                await _context.CartItems.AddAsync(cartItem);
                await _context.SaveChangesAsync();
            }
            else
            {
                CartItem cartItemFromCart = shoppingCartFromDb.CartItems.FirstOrDefault(u => u.MenuItemId == menuItemId);

                if (cartItemFromCart == null)
                {
                    CartItem cartItem = new()
                    {
                        MenuItemId = menuItemId,
                        Quantity = updateByQuantity,
                        ShoppingCartId = shoppingCartFromDb.Id,
                        MenuItem = null
                    };

                    await _context.CartItems.AddAsync(cartItem);
                    await _context.SaveChangesAsync();
                }
                else
                {
                    int newMenuItemQuantity = cartItemFromCart.Quantity + updateByQuantity;

                    if(updateByQuantity == 0 || newMenuItemQuantity <= 0)
                    {
                        _context.CartItems.Remove(cartItemFromCart);

                        if(shoppingCartFromDb.CartItems.Count() == 1)
                            _context.ShoppingCarts.Remove(shoppingCartFromDb);

                        await _context.SaveChangesAsync();
                    }
                    else
                    {
                        cartItemFromCart.Quantity = newMenuItemQuantity;
                        await _context.SaveChangesAsync();
                    }
                }
            }

            _response.IsSuccess = true;
            _response.StatusCode = HttpStatusCode.Created;
            return Ok(_response);
        }
    }
}
