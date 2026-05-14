using System;

namespace StudentGroupManagement
{
    public abstract class Shape
    {
        public string Name { get; set; }
        public string Color { get; set; }

        protected Shape(string name, string color)
        {
            Name = name;
            Color = color;
        }

        public virtual double CalculateArea()
        {
            return 0;
        }

        public virtual double CalculatePerimeter()
        {
            return 0;
        }

        public abstract string GetDescription();

        public override string ToString()
        {
            return $"{Name} ({Color}) - Area: {CalculateArea():F2}, Perimeter: {CalculatePerimeter():F2}";
        }
    }
}
