import { Outfit } from "next/font/google";
import "./globals.css";
import "./index.css";

const outfit = Outfit({
  subsets: ["latin"],
  weight: ["400", "500", "600", "700"],
  variable: "--font-outfit",
});

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
      <html
          lang="en"
          className={`${outfit.variable} h-full antialiased`}
      >
      <body className="min-h-full flex flex-col font-sans">{children}</body>
      </html>
  );
}
