using System;
using System.Collections.Generic;
using System.Text;
using Blog.Domain.Common;


namespace Blog.Domain.Entities
{
    public class Category : BaseEntity
    {
        private readonly List<Post> _posts = new();
        private Category() { }
        public Category(string name, string description)
        {
            SetName(name);
            SetDescription(description);
        }
        public String Name { get; private set; } = String.Empty;
        public String Description { get; private set; } = String.Empty;
        public IReadOnlyCollection<Post> Posts => _posts.AsReadOnly();
        public void SetName(string name) =>
            Name = string.IsNullOrWhiteSpace(name)
            ? throw new ArgumentException("Name cannot be empty or whitespace.", nameof(name)) : name.Trim();

        public void SetDescription(string description) =>
            Description = string.IsNullOrWhiteSpace(description)
            ? throw new ArgumentException("Description cannot be empty or whitespace.", nameof(description)) : description.Trim();

    }
}
