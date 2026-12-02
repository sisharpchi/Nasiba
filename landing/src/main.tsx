import { createRoot } from "react-dom/client";
import { LandingPage } from "./LandingPage";
import { releaseConfiguration } from "./release";
import "./style.css";

const root = document.getElementById("root");
if (!root) throw new Error("Landing page root is missing");

createRoot(root).render(
  <LandingPage release={releaseConfiguration(import.meta.env)} />,
);
