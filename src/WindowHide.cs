// Recovered from the verified R5 preview assembly. Native helpers are shared with WindowPerch.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DeskMate
{
	public sealed partial class PetWindow
	{
		private sealed class HideScene
		{
			internal IntPtr Host;

			internal IntPtr Monitor;

			internal uint Process;

			internal uint Thread;

			internal string Art;

			internal int HomeX;

			internal int HomeY;

			internal int Width;

			internal int Height;

			internal int SpriteDx;

			internal int SpriteDy;

			internal int SpriteW;

			internal int SpriteH;

			internal int Edge;

			internal int StartEdge;

			internal int Y;

			internal int Outside;

			internal int Hidden;

			internal int Peek;

			internal bool RightSide;

			internal bool Click;

			internal bool Found;

			internal double Dpi;

			internal double LastX;

			internal double LastY;

			internal PerchRect Work;

			internal HideTravel EnterTravel;

			internal HideTravel ExitTravel;

			internal long Began;

			internal long Probe;

			internal long ExitAt = -1L;

			internal double ExitX;

			internal double ExitY;

			internal BitmapSource[][] Cels;

			internal int Displayed = -1;

			internal int Direction;
		}

		private HideScene hideScene;
		private long hideDue;

		private void PlanHide(long now, bool initial)
		{
			hideDue = now + 1000 * random.Next(initial ? 22 : 36, initial ? 28 : 46);
		}

		private bool MayHide()
		{
			if (WindowHideMotion.Role(currentArtId) && base.IsVisible && !disposed && !perchAligned && perchTarget == IntPtr.Zero && !CompanionOccupied() && !PerformingPaper && !PaperPlaneActive && !app.FocusActive)
			{
				return !kuronekoClicks.HasPending;
			}
			return false;
		}

		private bool TryStartWindowHide(long now)
		{
			if (!WindowHideMotion.Role(currentArtId) || StaticBeach || beachChangeAt>=0 ||
                (ChitogeWardrobe.IsBeach(currentArtId) && !Studio.HasBeachAsset("window-hide-"+currentArtId+"-crouch.png")))
			{
				return false;
			}
			if (hideDue == 0L)
			{
				PlanHide(now, true);
				return false;
			}
			if (now < hideDue || !MayHide() || ShowingDesktopScene || row != 0 || activePoses != null || bridgeKind != null)
			{
				return false;
			}
			IntPtr previous = PerchPhysicalCoordinates();
			HideScene best;
			try
			{
				if (!FindHidingEdge(out best))
				{
					hideDue = now + 23000;
					return false;
				}
			}
			finally
			{
				RestorePerchDpi(previous);
			}
			PlanHide(now, false);
			BitmapSource[][] array = LoadHideCels(currentArtId);
			if (array == null)
			{
				return false;
			}
			ClearKuronekoMoment();
			best.Art = currentArtId;
			best.Cels = array;
			best.StartEdge = best.Edge;
			best.EnterTravel = new HideTravel(best.Hidden - best.HomeX, best.SpriteW, best.Art);
			best.ExitTravel = new HideTravel(best.Outside - best.HomeX, best.SpriteW, best.Art);
			best.Began = now;
			best.Probe = now + 140;
			best.LastX = best.HomeX;
			best.LastY = best.HomeY;
			hideScene = best;
			sprite.SetCharacterAlphaHit(true);
			speechUntil = 0L;
			bubble.Visibility = Visibility.Collapsed;
			RefreshBagAttachment();
			System.Windows.Controls.Image image = parkedProp;
			Visibility visibility = (parkedMusicGuitar.Visibility = Visibility.Collapsed);
			image.Visibility = visibility;
			return true;
		}

		private bool FindHidingEdge(out HideScene best)
		{
			best = null;
			NativeRect rect;
			if (handle == IntPtr.Zero || sprite.ActualWidth < 30.0 || !GetWindowRect(handle, out rect))
			{
				return false;
			}
			PresentationSource presentationSource = PresentationSource.FromVisual(sprite);
			if (presentationSource == null || presentationSource.CompositionTarget == null)
			{
				return false;
			}
			double m = presentationSource.CompositionTarget.TransformToDevice.M11;
			System.Windows.Point point = sprite.PointToScreen(default(System.Windows.Point));
			IntPtr intPtr = MonitorFromWindow(handle, 2u);
			PerchRect work;
			if (!TryReadPerchWork(intPtr, out work))
			{
				return false;
			}
			int num = (int)Math.Round(point.X - (double)rect.Left);
			int spriteDy = (int)Math.Round(point.Y - (double)rect.Top);
			int num2 = (int)Math.Round(sprite.ActualWidth * m);
			int num3 = (int)Math.Round(sprite.ActualHeight * m);
			int width = rect.Right - rect.Left;
			int height = rect.Bottom - rect.Top;
			if (num2 < 35 || num3 < 35 || !WindowHideMotion.Fit(rect.Left, rect.Top, width, height, work))
			{
				return false;
			}
			double num4 = (double)num2 * 3.1;
			HashSet<IntPtr> hashSet = new HashSet<IntPtr>();
			IntPtr intPtr2 = GetTopWindow(IntPtr.Zero);
			while (intPtr2 != IntPtr.Zero && hashSet.Count < 90 && hashSet.Add(intPtr2))
			{
				NativeRect rect2;
				uint process;
				uint thread;
				PerchRect rectangle;
				if (!(intPtr2 == handle) && GetWindowRect(intPtr2, out rect2) && rect2.Right >= rect.Left - num2 * 3 && rect2.Left <= rect.Right + num2 * 3 && rect2.Bottom >= rect.Top - num3 && rect2.Top <= rect.Bottom + num3 && !IsIconic(intPtr2) && IsPerchCandidate(intPtr2, out process, out thread) && !IsPerchCloaked(intPtr2) && TryReadWindowBounds(intPtr2, out rectangle) && !((double)rectangle.Width < (double)num2 * 1.05) && !((double)rectangle.Height < (double)num3 * 1.2))
				{
					for (int i = 0; i < 2; i++)
					{
						HideScene hideScene = new HideScene
						{
							Host = intPtr2,
							Process = process,
							Thread = thread,
							Monitor = intPtr,
							Work = work,
							HomeX = rect.Left,
							HomeY = rect.Top,
							Width = width,
							Height = height,
							SpriteDx = num,
							SpriteDy = spriteDy,
							SpriteW = num2,
							SpriteH = num3,
							RightSide = (i == 1),
							Dpi = m
						};
						if (SetHideEdge(hideScene, rectangle, false))
						{
							double num5 = (double)Math.Abs(hideScene.Outside - rect.Left) + (double)Math.Abs(hideScene.Y - rect.Top) * 1.8;
							int num6 = rect.Left + num + num2 / 2;
							if (!(hideScene.RightSide ? (num6 < hideScene.Edge - 5) : (num6 > hideScene.Edge + 5)) && !(num5 > num4))
							{
								num4 = num5;
								best = hideScene;
							}
						}
					}
				}
				intPtr2 = GetWindow(intPtr2, 2u);
			}
			return best != null;
		}

		private bool SetHideEdge(HideScene s, PerchRect r, bool tracking)
		{
			int num = (s.RightSide ? r.Right : r.Left);
			int num2 = Math.Max(r.Top + 20, s.Work.Top + s.SpriteDy + 3);
			int num3 = Math.Min(r.Bottom - s.SpriteH - 7, s.Work.Bottom - (s.Height - s.SpriteDy) - 3);
			if (num3 < num2)
			{
				return false;
			}
			int num4 = s.HomeY + s.SpriteDy;
			if (num4 < num2 || num4 > num3)
			{
				return false;
			}
			int num5 = num4 - s.SpriteDy;
			int num6 = (s.RightSide ? (num + (int)((double)s.SpriteW * 0.03) - s.SpriteDx) : (num - s.SpriteW - (int)((double)s.SpriteW * 0.03) - s.SpriteDx));
			int num7 = (s.RightSide ? (num - s.SpriteW - 3 - s.SpriteDx) : (num + 3 - s.SpriteDx));
			double exposure=UmaruPack.IsArt(currentArtId)?.59:ChitogeWardrobe.IsBeach(currentArtId)?.525:.40;
            int peek=s.RightSide?num-(int)(s.SpriteW*(1-exposure))-s.SpriteDx:
                num-(int)(s.SpriteW*exposure)-s.SpriteDx;
			if (!WindowHideMotion.Fit(num6, num5, s.Width, s.Height, s.Work) || !WindowHideMotion.Fit(num7, num5, s.Width, s.Height, s.Work))
			{
				return false;
			}
			if (tracking && (Math.Abs(num - s.StartEdge) > s.SpriteW / 3 || Math.Abs(num5 - s.Y) > s.SpriteH / 4))
			{
				return false;
			}
			NativePoint point = new NativePoint
			{
				X = num + (s.RightSide ? (-13) : 13),
				Y = num4 + s.SpriteH / 3
			};
			if (MonitorFromPoint(point, 0u) != s.Monitor)
			{
				return false;
			}
			IntPtr intPtr = HideWindowFromPoint(point);
			if (intPtr != handle && HideGetAncestor(intPtr, 2u) != s.Host)
			{
				return false;
			}
			s.Edge = num;
			s.Y = num5;
			s.Outside = num6;
			s.Hidden = num7;
			s.Peek = peek;
			return true;
		}

		private bool RenderWindowHide(long now)
		{
			HideScene hideScene = this.hideScene;
			if (hideScene == null)
			{
				return false;
			}
			if (!MayHide() || hideScene.Art != currentArtId || now - hideScene.Began > 29000)
			{
				StopWindowHide(true);
				return false;
			}
			IntPtr previous = PerchPhysicalCoordinates();
			try
			{
				if (now >= hideScene.Probe && hideScene.ExitAt < 0)
				{
					hideScene.Probe = now + 130;
					uint process;
					PerchRect rectangle;
					if (GetWindowThreadProcessId(hideScene.Host, out process) != hideScene.Thread || process != hideScene.Process || !IsWindowVisible(hideScene.Host) || IsIconic(hideScene.Host) || IsPerchCloaked(hideScene.Host) || !TryReadWindowBounds(hideScene.Host, out rectangle) || !SetHideEdge(hideScene, rectangle, true))
					{
						if (now - hideScene.Began < hideScene.EnterTravel.Entry / 2)
						{
							StopWindowHide(true);
							return false;
						}
						BeginHideExit(hideScene, now, false);
					}
				}
				long num = now - hideScene.Began;
				if (hideScene.ExitAt < 0 && num >= hideScene.EnterTravel.Entry + 15300)
				{
					BeginHideExit(hideScene, now, false);
				}
				bool flag = true;
				HideBeat hideBeat;
				double a2;
				double a3;
				int num4;
				if (hideScene.ExitAt >= 0)
				{
					long num2 = now - hideScene.ExitAt;
					int num3 = WindowHideMotion.RevealHold(hideScene.Found, hideScene.Art);
					if (num2 >= num3 + hideScene.ExitTravel.Return)
					{
						StopWindowHide(true);
						return false;
					}
					bool flag2 = num2 >= num3;
					hideBeat = (flag2 ? WindowHideMotion.Walk(num2 - num3, hideScene.ExitTravel) : WindowHideMotion.Exit(num2, hideScene.Found, hideScene.Art));
					double a = (flag2 ? ((double)hideScene.Outside) : WindowHideMotion.Between(hideScene.ExitX, hideScene.Outside, hideBeat.Progress));
					double v = (flag2 ? hideBeat.Progress : 0.0);
					a2 = WindowHideMotion.Between(a, hideScene.HomeX, v);
					a3 = WindowHideMotion.Between(WindowHideMotion.Between(hideScene.ExitY, hideScene.Y, hideBeat.Progress), hideScene.HomeY, v);
					flag = num2 < WindowHideMotion.RevealSlide(hideScene.Found, hideScene.Art);
					num4 = ((!hideScene.RightSide) ? 1 : (-1));
					if (hideScene.Found && num2 > ((hideScene.Art == "kuroneko") ? 1520 : 900) && speechUntil == 0L)
					{
						Say(WindowHideMotion.FoundLine(hideScene.Art));
					}
				}
				else if (num < hideScene.EnterTravel.Entry)
				{
					hideBeat = WindowHideMotion.Approach(num, hideScene.EnterTravel);
					a2 = WindowHideMotion.Between(hideScene.HomeX, hideScene.Hidden, hideBeat.Progress);
					a3 = WindowHideMotion.Between(hideScene.HomeY, hideScene.Y, hideBeat.Progress);
					num4 = (hideScene.RightSide ? 1 : (-1));
				}
				else
				{
					hideBeat = WindowHideMotion.Search(num - hideScene.EnterTravel.Entry, hideScene.Art);
					a2 = WindowHideMotion.Between(hideScene.Hidden, hideScene.Peek, hideBeat.Progress);
					a3 = hideScene.Y;
                    if(ChitogeWardrobe.IsBeach(hideScene.Art))
                        a3-=WindowHideMotion.BeachPeekRaise(hideBeat.Progress,hideScene.SpriteH);
					num4 = ((!hideScene.RightSide) ? 1 : (-1));
				}
				int num5 = (int)Math.Round(a2);
				int num6 = (int)Math.Round(a3);
				if (!WindowHideMotion.Fit(num5, num6, hideScene.Width, hideScene.Height, hideScene.Work))
				{
					StopWindowHide(true);
					return false;
				}
				if (num5 != (int)Math.Round(hideScene.LastX) || num6 != (int)Math.Round(hideScene.LastY))
				{
					Position(num5, num6);
				}
				hideScene.LastX = num5;
				hideScene.LastY = num6;
				hideScene.Click = hideScene.ExitAt < 0 && hideBeat.Click;
				if (hideScene.Displayed != hideBeat.Frame || hideScene.Direction != num4)
				{
					ShowPose(hideScene.Cels[(num4 < 0) ? 1u : 0u][hideBeat.Frame]);
					hideScene.Displayed = hideBeat.Frame;
					hideScene.Direction = num4;
				}
				if (flag)
				{
					double num7 = WindowHideMotion.ClipX(hideScene.Edge, num5 + hideScene.SpriteDx, hideScene.Dpi, sprite.ActualWidth);
					sprite.Clip = new RectangleGeometry(hideScene.RightSide ? new Rect(num7, 0.0, sprite.ActualWidth - num7, sprite.ActualHeight) : new Rect(0.0, 0.0, num7, sprite.ActualHeight));
				}
				else
				{
					sprite.Clip = null;
				}
				return true;
			}
			finally
			{
				RestorePerchDpi(previous);
			}
		}

		private void BeginHideExit(HideScene s, long now, bool found)
		{
			if (s.ExitAt < 0)
			{
				s.ExitAt = now;
				s.ExitX = s.LastX;
				s.ExitY = s.LastY;
				s.Click = false;
				s.Found = found;
				s.ExitTravel = new HideTravel(s.Outside - s.HomeX, s.SpriteW, s.Art);
			}
		}

		private bool FoundHidingPet()
		{
			if (hideScene == null)
			{
				return false;
			}
			if (hideScene.Click)
			{
				BeginHideExit(hideScene, clock.ElapsedMilliseconds, true);
				return true;
			}
			if (hideScene.ExitAt < 0 && clock.ElapsedMilliseconds - hideScene.Began >= hideScene.EnterTravel.Entry)
			{
				return true;
			}
			StopWindowHide(true);
			return false;
		}

		private void StopWindowHide(bool returnHome)
		{
			HideScene hideScene = this.hideScene;
			if (hideScene == null)
			{
				return;
			}
			this.hideScene = null;
			sprite.Clip = null;
			sprite.SetCharacterAlphaHit(character=="kuroneko" || UmaruPack.IsArt(currentArtId) || BeachMotionReady(currentArtId));
			if (returnHome && handle != IntPtr.Zero && !disposed)
			{
				IntPtr previous = PerchPhysicalCoordinates();
				try
				{
					Position(hideScene.HomeX, hideScene.HomeY);
				}
				finally
				{
					RestorePerchDpi(previous);
				}
			}
			if (hideScene.Found)
			{
				speechUntil = 0L;
				bubble.Visibility = Visibility.Collapsed;
			}
			if (!disposed)
			{
				RefreshBagAttachment();
				SetEffect(Idle, 0);
				ambientAt = Math.Max(ambientAt, clock.ElapsedMilliseconds + 2300);
			}
		}

        private BitmapSource[][] LoadBeachHideCels(string role)
        {
            string file="window-hide-"+role+"-crouch.png";
            if (!Studio.HasBeachAsset(file) || currentArtId!=role)return null;
            var src=LoadArt(ChitogeWardrobe.Role);
            if(src==null || src.Length<11)return null;
            var crouch=Ui.Bitmap(app.Asset(file));
            if(crouch.PixelWidth!=192 || crouch.PixelHeight!=208)return null;
            var mirrored=new TransformedBitmap(crouch,new ScaleTransform(-1,1));mirrored.Freeze();
            var result=new BitmapSource[2][];
            for(int direction=0;direction<2;direction++)
            {
                var dst=new BitmapSource[48];result[direction]=dst;
                var walking=src[direction==0?Right:Leftward];
                var standing=src[Idle][0];
                var peek=direction==0?(BitmapSource)crouch:mirrored;
                for(int i=0;i<48;i++)dst[i]=standing;
                for(int i=36;i<44;i++)dst[i]=walking[i-36];
                dst[44]=walking[3];dst[45]=walking[4];
                dst[46]=dst[47]=direction==0?(BitmapSource)mirrored:crouch;
                for(int i=24;i<=35;i++)dst[i]=peek;
                for(int i=17;i<=20;i++)dst[i]=peek;
                dst[21]=walking[0];dst[22]=walking[5];dst[23]=walking[6];
            }
            return result;
        }

		private BitmapSource[][] LoadHideCels(string role)
		{
			try
			{
                if(UmaruPack.IsArt(role))return LoadUmaruHideCels(role);
                if(ChitogeWardrobe.IsBeach(role))return LoadBeachHideCels(role);
				BitmapSource[][] array = new BitmapSource[2][]
				{
					new BitmapSource[48],
					new BitmapSource[48]
				};
				bool flag = WindowHideMotion.Roster(role);
				string[] array2 = ((!flag) ? new string[4] { "entry", "peek", "shy", "walk" } : new string[3] { "acting", "shy", "walk" });
				for (int i = 0; i < array2.Length; i++)
				{
					using (FileStream streamSource = File.OpenRead(app.Asset("window-hide-" + role + "-" + array2[i] + ".png")))
					{
						BitmapImage bitmapImage = new BitmapImage();
						bitmapImage.BeginInit();
						bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
						bitmapImage.StreamSource = streamSource;
						bitmapImage.EndInit();
						bitmapImage.Freeze();
						if (bitmapImage.PixelWidth != 768 || bitmapImage.PixelHeight != 624)
						{
							return null;
						}
						for (int j = 0; j < 12; j++)
						{
							CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapImage, new Int32Rect(j % 4 * 192, j / 4 * 208, 192, 208));
							croppedBitmap.Freeze();
							int num = (flag ? WindowHideMotion.RosterIndex(i, j) : (i * 12 + j));
							array[0][num] = croppedBitmap;
							TransformedBitmap transformedBitmap = new TransformedBitmap(croppedBitmap, new ScaleTransform(-1.0, 1.0));
							transformedBitmap.Freeze();
							array[1][num] = transformedBitmap;
						}
					}
				}
				return array;
			}
			catch (IOException)
			{
				return null;
			}
			catch (NotSupportedException)
			{
				return null;
			}
			catch (FormatException)
			{
				return null;
			}
		}

		[DllImport("user32.dll", EntryPoint = "WindowFromPoint")]
		private static extern IntPtr HideWindowFromPoint(NativePoint point);

		[DllImport("user32.dll", EntryPoint = "GetAncestor")]
		private static extern IntPtr HideGetAncestor(IntPtr window, uint flags);
	}
}
