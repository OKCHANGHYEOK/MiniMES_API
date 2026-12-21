using MiniMES_API.DTOs;

namespace MiniMES_API.Entities;

public class BaseEntity
{
    public DateTimeOffset CreatedAt { get; set; }
    public int CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
    public bool IsActive { get; set; } = true;

    public T? ToResponse<T>() where T : BaseDTO, new()
    {
        var props = typeof(T).GetProperties();
        if (props is null)
            return null;

        var item = new T();

        foreach (var prop in props)
        {
            var sourceProperty = GetType().GetProperty(prop.Name);
            if (sourceProperty is null || !prop.CanWrite)
            {
                continue;
            }

            var value = sourceProperty.GetValue(this);
            prop.SetValue(item, value);
        }

        return item;
    }
}

