-- seed.sql : Sample portfolio courses, projects, and project images
-- Run after schema.sql.

INSERT INTO portfolio.course (course_code, course_title, term_taken, units, description) VALUES
  ('DBMWEB1', 'Database Management and Web Systems', '1st Sem SY 2026-2027', 3.0, 'Relational modeling, SQL, PostgreSQL/Supabase, and ASP.NET Core MVC web applications.'),
  ('NETSEC2', 'Network Infrastructure and Security', '1st Sem SY 2026-2027', 3.0, 'Routing protocols, VLANs, access control lists, server administration, and vulnerability analysis.'),
  ('GAME3D1', '3D Modeling and Interactive Media', '2nd Sem SY 2025-2026', 3.0, 'Hard-surface 3D asset creation, PBR/game texturing, and custom vehicle/environment builds.');

INSERT INTO portfolio.project (course_id, project_title, summary, repo_url, video_url, created_at) VALUES
  (1, 'Library Lending System', 'ASP.NET Core MVC CRUD application connected to Supabase PostgreSQL using Npgsql and User Secrets.', 'https://github.com/UBSITHaliliCarl/library', 'https://youtu.be/dQw4w9WgXcQ', '2026-10-15'),
  (1, 'BSIT Student Portfolio', 'Viewer and editor portfolio web app featuring transactional multi-image project saves and regex validation.', 'https://github.com/UBSITHaliliCarl/portfolio', 'https://www.youtube.com/watch?v=dQw4w9WgXcQ', '2026-11-20'),
  (2, 'Enterprise Campus Network Lab', 'Multi-site OSPF and VLAN network topology with ACL filtering and Windows Server simulations.', NULL, NULL, '2026-09-18'),
  (3, 'Custom Vehicle & Texture Pack', 'Custom 3D vehicle models, UV layouts, and stylized textures built for interactive simulation environments.', 'https://github.com/UBSITHaliliCarl/vehicle-assets', 'https://youtu.be/dQw4w9WgXcQ', '2026-05-10');

INSERT INTO portfolio.project_image (project_id, image_url, caption) VALUES
  (1, 'https://images.unsplash.com/photo-1507842217343-583bb7270b66?w=800', 'Catalogue list and lending schema overview'),
  (1, 'https://images.unsplash.com/photo-1521587760476-6c12a4b040da?w=800', 'Book and member management forms'),
  (2, 'https://images.unsplash.com/photo-1517694712202-14dd9538aa97?w=800', 'Portfolio viewer and editor dashboard'),
  (3, 'https://images.unsplash.com/photo-1558494949-ef010cbdcc31?w=800', 'Core router and server rack topology'),
  (4, 'https://images.unsplash.com/photo-1542751371-adc38448a05e?w=800', '3D asset render showcase');
