using Microsoft.AspNetCore.Mvc;
using RedMangoApi.Data;
using RedMangoApi.Models;
using RedMangoApi.Models.DTO;
using RedMangoApi.Services;
using RedMangoApi.Utility;
using System.Net;

namespace RedMangoApi.Controllers
{
    [Route("api/MenuItem")]
    [ApiController]
    public class MenuItemController : ControllerBase
    {
        private ApplicationDbContext _context;
        private ApplicationResponse _response;
        private IBlobService _blobService;
        public MenuItemController(ApplicationDbContext context, IBlobService blobService)
        {
            _context = context;
            _response = new ApplicationResponse();
            _blobService = blobService;
        }

        [HttpGet]
        public async Task<IActionResult> GetMenuItems()
        {
            _response.Result = _context.MenuItems;
            _response.StatusCode = HttpStatusCode.OK;
            return Ok(_response);
        }

        [HttpGet("{id:int}", Name = "GetMenuItem")]
        public async Task<IActionResult> GetMenuItem(int id)
        {
            if(id == 0)
            {
                _response.StatusCode = HttpStatusCode.BadRequest;
                _response.IsSuccess = false;
                return BadRequest(_response);
            }

            MenuItem result = await _context.MenuItems.FindAsync(id);

            if (result == null) {
                _response.StatusCode = HttpStatusCode.NotFound;
                _response.IsSuccess = false;
                return NotFound(_response);
            }

            _response.Result = result;
            _response.StatusCode = HttpStatusCode.OK;
            return Ok(_response);
        } 

        [HttpPost]
        public async Task<ActionResult<ApplicationResponse>> CreateMenuItem([FromForm]CreateMenuItemDTO createMenuItemDTO) 
        {
            try
            {
                if (ModelState.IsValid) 
                { 
                    if(createMenuItemDTO.File != null && createMenuItemDTO.File.Length > 0)
                    {
                        string fileName = $"{Guid.NewGuid()}{Path.GetExtension(createMenuItemDTO.File.FileName)}";

                        MenuItem menuItem = new MenuItem{
                            Name = createMenuItemDTO.Name,
                            Description = createMenuItemDTO.Description,
                            SpecialTag = createMenuItemDTO.SpecialTag,
                            Category = createMenuItemDTO.Category,
                            Price = createMenuItemDTO.Price,
                            Image = await _blobService.UploadBlob(fileName, SD.SD_Storage_Container_Name, createMenuItemDTO.File)
                        };

                        _context.Add(menuItem);
                        _context.SaveChanges();

                        _response.StatusCode=HttpStatusCode.Created;
                        _response.Result = menuItem;
                        return CreatedAtRoute("GetMenuItem", new { id = menuItem.Id }, _response);
                    }
                }

                _response.StatusCode = HttpStatusCode.BadRequest;
                _response.IsSuccess = false;
                return BadRequest();
            }
            catch (Exception ex) {
                _response.StatusCode =HttpStatusCode.InternalServerError;
                _response.Errors = new List<string>() { ex.ToString()};
                _response.IsSuccess = false;
            }
            return _response;
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ApplicationResponse>> UpdateMenuItem(int id, [FromForm] UpdateMenuItemDTO updateMenuItemDTO)
        {
            try
            {
                if(ModelState.IsValid)
                {
                    if (id == 0 || id != updateMenuItemDTO.id)
                    {
                        _response.StatusCode = HttpStatusCode.BadRequest;
                        _response.IsSuccess = false;
                        return BadRequest();
                    }

                    var menuItemFromDb = await _context.MenuItems.FindAsync(id);

                    if (menuItemFromDb == null)
                    {
                        _response.StatusCode = HttpStatusCode.BadRequest;
                        _response.IsSuccess = false;
                        return BadRequest();
                    }

                    menuItemFromDb.Name = updateMenuItemDTO.Name;
                    menuItemFromDb.Description = updateMenuItemDTO.Description;
                    menuItemFromDb.Price = updateMenuItemDTO.Price;
                    menuItemFromDb.SpecialTag = updateMenuItemDTO.SpecialTag;
                    menuItemFromDb.Category = updateMenuItemDTO.Category;

                    if (updateMenuItemDTO.File != null && updateMenuItemDTO.File.Length > 0)
                    {
                        await _blobService.DeleteBlob(menuItemFromDb.Image.Split('/').Last(), SD.SD_Storage_Container_Name);

                        string fileName = $"{Guid.NewGuid()}{Path.GetExtension(updateMenuItemDTO.File.FileName)}";
                        menuItemFromDb.Image = await _blobService.UploadBlob(fileName, SD.SD_Storage_Container_Name, updateMenuItemDTO.File);
                    }

                    _context.Update(menuItemFromDb);
                    _context.SaveChanges();
                    _response.StatusCode = HttpStatusCode.NoContent;
                }
            }
            catch (Exception ex) 
            {
                _response.StatusCode = HttpStatusCode.InternalServerError;
                _response.Errors = new List<string>() { ex.ToString() };
                _response.IsSuccess = false;
            }
            return _response;
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult<ApplicationResponse>> Delete(int id)
        {
            try
            {
                if (id == 0)
                {
                    _response.StatusCode = HttpStatusCode.BadRequest;
                    _response.IsSuccess = false;
                    return BadRequest();
                }

                MenuItem deleteMenuItemFromDb = await _context.MenuItems.FindAsync(id);

                if (deleteMenuItemFromDb == null)
                {
                    _response.StatusCode = HttpStatusCode.BadRequest;
                    _response.IsSuccess = false;
                    return BadRequest();
                }

                await _blobService.DeleteBlob(deleteMenuItemFromDb.Image.Split('/').Last(), SD.SD_Storage_Container_Name);

                _context.Remove(deleteMenuItemFromDb);
                _context.SaveChanges();
                _response.StatusCode = HttpStatusCode.NoContent;
            }
            catch (Exception ex) 
            {
                _response.StatusCode = HttpStatusCode.InternalServerError;
                _response.Errors = new List<string>() { ex.ToString() };
                _response.IsSuccess = false;
            }
            return _response;
        }
    }
}