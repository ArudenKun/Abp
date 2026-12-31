using System;
using TemplateApp.Authors;
using TemplateApp.Books;

namespace TemplateApp.Models;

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
