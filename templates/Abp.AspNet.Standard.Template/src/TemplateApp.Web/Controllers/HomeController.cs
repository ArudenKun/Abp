using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.Controllers;

namespace TemplateApp.Controllers;

public class HomeController : AbpController
{
    public virtual ActionResult Index()
    {
        return View();
    }
}
