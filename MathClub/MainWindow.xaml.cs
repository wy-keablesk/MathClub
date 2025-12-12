using HelixToolkit.Wpf;
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace MathClub
{
	public partial class MainWindow : Window
	{

		private LinesVisual3D _axes;
		private LinesVisual3D _lines;

		// Data backing the points: x, yStart, yEnd
		private readonly List<(double x, double yStart, double yEnd)> _pointData = new();

		// Animation state
		private readonly Stopwatch _stopwatch = new();
		private bool _pointsCreated = false;
		private bool _isAnimating = false;
		private const double AnimationDurationSeconds = 2.0;

		// Domain and scaling
		private const int NumPoints = 21;          
		private const double xMin = -10.0;
		private const double xMax = 10.0;
		private const double yMin = -10.0;
		private const double yMax = 10.0;
		// private const double FunctionScale = 0.1;  // scale x^2 so it fits in view

		private int index = 0;

		private Polygon polygon;

		private int step = -1;
		public MainWindow()
		{
			InitializeComponent();

			Loaded += (_, _) =>
			{
				InitializeScene();
				HookInput();
				AssignmentOne();
			};
		}
		private void InitializeScene()
		{
			View.Children.Clear();

			var cam = View.Camera as ProjectionCamera;
			if (cam != null)
			{
				cam.Position = new Point3D(0, 0, 10);
				cam.LookDirection = new Vector3D(0, 0, -10);
				cam.UpDirection = new Vector3D(0, 1, 0);
			}

			View.Children.Add(CreateAxes(xMin, xMax, yMin, yMax));

		}

		#region Animation
		private void StartAnimation()
		{
			_stopwatch.Reset();
			_stopwatch.Start();
			_isAnimating = true;

			CompositionTarget.Rendering -= OnRenderFrame;
			CompositionTarget.Rendering += OnRenderFrame;
		}

		private void OnRenderFrame(object? sender, EventArgs e)
		{
			if (!_isAnimating)
				return;

			double elapsed = _stopwatch.Elapsed.TotalSeconds;
			double t = elapsed / AnimationDurationSeconds;

			if (t >= 1.0)
			{
				t = 1.0;
				_isAnimating = false;
				_stopwatch.Stop();
				CompositionTarget.Rendering -= OnRenderFrame;
				Debug.WriteLine("[FunctionLerpDemo] Animation completed.");
			}
			var pts = new Point3DCollection();
			for (int i = 0; i < polygon.Points.Length; i++)
			{
				double x = polygon.Points[i].X;
				double y = polygon.Points[i].Y;
				double z = polygon.Points[i].Z;

				if (x <= polygon.AnimationTarget[i].X - 0.1 || x >= polygon.AnimationTarget[i].X + 0.1)
					x = Lerp(polygon.Points[i].X, polygon.AnimationTarget[i].X, 0.1);
				else
					x = polygon.AnimationTarget[i].X;

				if (y <= polygon.AnimationTarget[i].Y - 0.1 || y >= polygon.AnimationTarget[i].Y + 0.1)
					y = Lerp(polygon.Points[i].Y, polygon.AnimationTarget[i].Y, 0.1);
				else
					y = polygon.AnimationTarget[i].Y;

				if (z != polygon.AnimationTarget[i].Z - 0.1 || z >= polygon.AnimationTarget[i].Z + 0.1)
					z = Lerp(polygon.Points[i].Z, polygon.AnimationTarget[i].Z, 0.1);
				else
					z = polygon.AnimationTarget[i].Z;

				polygon.Points[i] = new Point3D(x, y, z);
			}
			_lines.Points = polygon.GetDrawingPoints();

			if (polygon.IsFinishedAnimating())
			{
				_isAnimating = false;
				_stopwatch.Stop();
				CompositionTarget.Rendering -= OnRenderFrame;
			}
		}

		private static double Lerp(double a, double b, double t)
		{
			return a + (b - a) * t;
		}

		private static double EaseInOutQuad(double t)
		{
			if (t < 0.5) return 2 * t * t;
			t = 1 - t;
			return 1 - 2 * t * t;
		}

		private static double transformXsquared(double x)
		{
			const double FunctionScale = 0.1;  // scale x^2 so it fits in view
			return FunctionScale * (x * x);
		}

		private static double transformSin(double x)
		{
			const double Frequency = 0.5; // controls how many oscillations
			const double Amplitude = 2.0; // controls height of oscillations
			return Amplitude * Math.Sin(Frequency * x);
		}
		#endregion Animation

		#region Assignments
		private void AssignmentOne()
		{
			polygon = new Polygon(new Point3D[5]
			{
				new Point3D(2, 2, 0),
				new Point3D(5, 2, 0),
				new Point3D(4, 4, 0),
				new Point3D(3, 4, 0),
				new Point3D(2, 3, 0),
			});

			_lines = polygon.Draw();

			View.Children.Add(_lines);
		}

		private void HelloHelix()
		{
			View.Children.Clear();

			var cam = View.Camera as ProjectionCamera;
			if (cam != null)
			{
				cam.Position = new Point3D(0, 0, 10);
				cam.LookDirection = new Vector3D(0, 0, -10);
				cam.UpDirection = new Vector3D(0, 1, 0);
			}

			var xAxis = CreateLine(
				new Point3D(0, 0, 0),
				new Point3D(5, 0, 0),
				Colors.Red,
				thickness: 2);

			var yAxis = CreateLine(
				new Point3D(0, 0, 0),
				new Point3D(0, 5, 0),
				Colors.Green,
				thickness: 2);

			View.Children.Add(xAxis);
			View.Children.Add(yAxis);

			var trianglePoints = new[]
			{
				new Point3D(0,   0, 0),
				new Point3D(3,   1, 0),
				new Point3D(1.5, 2, 0),
			};

			var triangle = CreatePolyline(trianglePoints, Colors.Blue, thickness: 2);
			View.Children.Add(triangle);

			var label = new BillboardTextVisual3D
			{
				Position = new Point3D(0.5, 2.5, 0),
				Text = "Hello, world!",
				FontSize = 24,
				Foreground = System.Windows.Media.Brushes.Black
			};
			View.Children.Add(label);
		}
		#endregion Assignments

		#region Draw
		private static LinesVisual3D CreateLine(
			Point3D start,
			Point3D end,
			Color color,
			double thickness = 1.0)
		{
			return new LinesVisual3D
			{
				Points = new Point3DCollection { start, end },
				Color = color,
				Thickness = thickness
			};
		}

		private static LinesVisual3D CreatePolyline(
			IEnumerable<Point3D> points,
			Color color,
			double thickness = 1.0)
		{
			var vertices = points.ToList();
			var collection = new Point3DCollection();

			// Each pair of consecutive vertices becomes a segment
			for (int i = 0; i < vertices.Count - 1; i++)
			{
				collection.Add(vertices[i]);
				collection.Add(vertices[i + 1]);
			}

			return new LinesVisual3D
			{
				Points = collection,
				Color = color,
				Thickness = thickness
			};
		}

		private static LinesVisual3D CreatePolyClosed(
					IEnumerable<Point3D> points,
			Color color,
			double thickness = 1.0)
		{
			var vertices = points.ToList();
			var collection = new Point3DCollection();

			// Each pair of consecutive vertices becomes a segment
			for (int i = 0; i < vertices.Count - 1; i++)
			{
				collection.Add(vertices[i]);
				collection.Add(vertices[i + 1]);
			}
			collection.Add(vertices[vertices.Count - 1]);
			collection.Add(vertices[0]);

			return new LinesVisual3D
			{
				Points = collection,
				Color = color,
				Thickness = thickness
			};
		}

		private LinesVisual3D CreateAxes(double minX, double maxX, double minY, double maxY)
		{
			var pts = new Point3DCollection
			{
				new Point3D(minX, 0, 0),
				new Point3D(maxX, 0, 0),
				new Point3D(0, minY, 0),
				new Point3D(0, maxY, 0)
			};

			return new LinesVisual3D
			{
				Points = pts,
				Color = Colors.Red,
				Thickness = 1
			};
		}
		#endregion Draw

		#region Input
		private void HookInput()
		{
			View.MouseLeftButtonDown += (_, __) => OnLeftMouseClick();
			//View.AddHandler(UIElement.MouseRightButtonDownEvent, new MouseButtonEventHandler((_, __) => OnRightMouseClick()), true);
		}

		private void OnLeftMouseClick()
		{
			if (!_isAnimating)
			{
				step++;
				switch (step)
				{
					case 0:
						//polygon.SetAnimation(AnimationType.Mirror, new Point3D(1, -1, 1));
					//	break;
					//case 1:
					//	polygon.SetAnimation(AnimationType.Translate, new Point3D(0, 5, 0));
					//	break;
					//case 2:
						polygon.SetAnimation(AnimationType.Scale, new Point3D(2, 2, 1));
						break;
					default:
						polygon.SetAnimation(AnimationType.Reset);
						step = -1;
						break;
				}
				StartAnimation();
			}
		}

		private void OnRightMouseClick()
		{
			int newPointX;
			if (polygon.Points[polygon.Points.Length - 1].X < (int)Math.Round(polygon.Points[0].X))
				newPointX = new Random().Next((int)Math.Round(polygon.Points[polygon.Points.Length-1].X), (int)Math.Round(polygon.Points[0].X));
			else
				newPointX = new Random().Next((int)Math.Round(polygon.Points[0].X), (int)Math.Round(polygon.Points[polygon.Points.Length - 1].X));

			int newPointY;
			if (polygon.Points[polygon.Points.Length - 1].Y < (int)Math.Round(polygon.Points[0].Y))
				newPointY = new Random().Next((int)Math.Round(polygon.Points[polygon.Points.Length - 1].Y), (int)Math.Round(polygon.Points[0].Y));
			else
				newPointY = new Random().Next((int)Math.Round(polygon.Points[0].Y), (int)Math.Round(polygon.Points[polygon.Points.Length - 1].Y));

			polygon.AddPoint(new Point3D(newPointX, newPointY, 0));
			polygon.Draw();
		}
		#endregion Input
	}

	#region Polygon
	class Polygon
	{
		private Point3D[] _points;
		public Point3D[] Points
		{
			get { return _points; }
			set { _points = value;  }
		}
		
		private Color _color = Colors.Blue;
		public Color Color
		{
			get { return _color; }
			set { _color = value; }
		}
		
		private double _lineThickness = 2;
		public double LineThickness
		{
			get { return _lineThickness; }
			set { _lineThickness = value; }
		}

		private Point3D[] _animationTarget;
		public Point3D[] AnimationTarget
		{
			get { return _animationTarget; }
			set { _animationTarget = value; }
		}

		private Point3D[] _originalTransform;
		public Polygon()
		{
			// Default constructor, minimum number of sides to be a polygon and not a line is 3
			_points = new Point3D[3];
			_animationTarget = new Point3D[3];
			_originalTransform = new Point3D[3];
		}

		public Polygon(int numSides)
		{
			_points = new Point3D[numSides];
			_animationTarget = new Point3D[numSides];
			_originalTransform = new Point3D[numSides];
		}

		public Polygon(Point3D[] points)
		{
			_points = points;
			_animationTarget = new Point3D[_points.Length];
			_originalTransform = new Point3D[_points.Length];
			for(int i = 0; i < _points.Length; i++)
				_originalTransform[i] = new Point3D(_points[i].X, _points[i].Y, _points[i].Z);
		}

		public Polygon(Polygon poly)
		{
			_points = poly.Points;
			_animationTarget = new Point3D[_points.Length];
			_originalTransform = _points;
		}

		public void AddPoint(Point3D point)
		{
			Point3D[] tempPoints = _points;
			_points = new Point3D[_points.Length + 1];
			for (int i = 0; i < tempPoints.Length; i++)
				_points[i] = tempPoints[i];

			_points[_points.Length - 1] = point;
		}

		public void AddPoint(Point3D point, int index)
		{

		}

		public void RemovePoint(int index)
		{
			if (index < 0 || index >= _points.Length)
				return;

			Point3D[] tempPoints = _points;
			_points = new Point3D[_points.Length - 1];
			for (int i = 0; i < tempPoints.Length; i++)
				if (i < index)
					_points[i] = tempPoints[i];
				else if (i > index)
					_points[i - 1] = tempPoints[i];

		}

		public Point3DCollection GetDrawingPoints()
		{
			var collection = new Point3DCollection();

			// Each pair of consecutive vertices becomes a segment
			for (int i = 0; i < _points.Length - 1; i++)
			{
				collection.Add(_points[i]);
				collection.Add(_points[i + 1]);
			}
			collection.Add(_points[_points.Length - 1]);
			collection.Add(_points[0]);

			return collection;
		}

		public LinesVisual3D Draw()
		{
			var collection = new Point3DCollection();

			// Each pair of consecutive vertices becomes a segment
			for (int i = 0; i < _points.Length - 1; i++)
			{
				collection.Add(_points[i]);
				collection.Add(_points[i + 1]);
			}
			collection.Add(_points[_points.Length - 1]);
			collection.Add(_points[0]);

			return new LinesVisual3D
			{
				Points = collection,
				Color = _color,
				Thickness = _lineThickness
			};
		}

		public void SetAnimation(AnimationType animationType, Point3D target = new Point3D())
		{
			_animationTarget = new Point3D[_points.Length];
			switch (animationType)
			{
				case (AnimationType.Translate):
					for (int i = 0; i < _points.Length; i++)
						_animationTarget[i] = new Point3D(_points[i].X + target.X, _points[i].Y + target.Y, _points[i].Z + target.Z);
					break;
				case (AnimationType.Rotate):

					break;
				case (AnimationType.Scale):
					for (int i = 0; i < _points.Length; i++)
						_animationTarget[i] = new Point3D(_points[i].X * target.X, _points[i].Y * target.Y, _points[i].Z * target.Z);
					break;
				case AnimationType.Reset:
					_animationTarget = _originalTransform;
					break;
				default:
					break;
			}		
		}

		public bool IsFinishedAnimating()
		{
			for(int i = 0; i < _points.Length; i++)
				if (_points[i].X != _animationTarget[i].X || _points[i].Y != _animationTarget[i].Y || _points[i].Z != _animationTarget[i].Z)
					return false;

			return true;
		}
	}
	enum AnimationType
	{
		Translate,
		Rotate,
		Scale,
		Reset,
		Other
	}

	#endregion Polygon
}