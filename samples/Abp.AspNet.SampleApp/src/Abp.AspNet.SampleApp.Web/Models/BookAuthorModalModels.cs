using System;
using Abp.AspNet.SampleApp.Authors;
using Abp.AspNet.SampleApp.Books;

namespace Abp.AspNet.SampleApp.Models;

public class EditBookModalModel
{
    public Guid Id { get; set; }
    public CreateUpdateBookDto Book { get; set; } = new();
}

public class EditAuthorModalModel
{
    public Guid Id { get; set; }
    public CreateUpdateAuthorDto Author { get; set; } = new();
}
